using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Racing
{
    public enum RacePhase { NotStarted, Countdown, Racing, Finished }

    public class RaceManager : MonoBehaviour
    {
        [Header("Race setup")]
        [SerializeField] private SplineTrack track;
        [SerializeField] private TrackInfo trackInfo;
        [SerializeField] private RaceType raceType = RaceType.Circuit;
        [SerializeField] private AIDifficulty aiDifficulty = AIDifficulty.Normal;
        [SerializeField] private int totalLaps = 2;
        [SerializeField] private float countdownSeconds = 3f;

        [Header("Participants")]
        [SerializeField] private Transform playerCar;
        [SerializeField] private List<AIRivalController> aiRivals = new List<AIRivalController>();

        [Header("Audio")]
        [SerializeField] private AudioClip countdownClip;
        [SerializeField] private AudioClip goClip;
        [SerializeField] private AudioClip finishClip;

        public RacePhase Phase { get; private set; } = RacePhase.NotStarted;
        public RaceTypeRules Rules { get; private set; }
        public float RaceTime { get; private set; }
        public int PlayerPosition { get; private set; } = 1;
        public int PlayerLap { get; private set; } = 1;
        public IReadOnlyList<RaceParticipant> Participants => _participants;
        public event Action<RaceParticipant> OnParticipantFinished;
        public event Action<int> OnPlayerPositionChanged;
        public event Action<int> OnLapChanged;
        public event Action<int> OnEliminated;
        public event Action<RacePhase> OnPhaseChanged;

        private readonly List<RaceParticipant> _participants = new List<RaceParticipant>();
        private EliminationTracker _elimination;
        private float _lastPositionCheck;
        private bool _playerFinished;

        private void Awake()
        {
            if (track == null) track = FindObjectOfType<SplineTrack>();
            if (trackInfo == null) trackInfo = TrackDatabase.AllTracks[0];
            Rules = RaceTypeRules.For(raceType, totalLaps);
            totalLaps = Rules.TotalLaps;
        }

        private void Start() => _ = StartRaceAsync();

        public async Task StartRaceAsync()
        {
            BuildParticipants();
            _elimination = new EliminationTracker(_participants);
            Phase = RacePhase.Countdown;
            OnPhaseChanged?.Invoke(Phase);
            if (ServiceLocator.TryGet<IAnalyticsService>(out var analytics)) analytics.LogRaceStart(trackInfo.trackId, "player_car");
            var audio = ServiceLocator.TryGet<IAudioService>(out var a) ? a : null;
            float t = countdownSeconds;
            while (t > 0f)
            {
                if (audio != null && countdownClip != null) audio.PlaySFX(countdownClip, 0.9f);
                await Task.Delay(1000);
                t -= 1f;
            }
            if (audio != null && goClip != null) audio.PlaySFX(goClip, 1f);
            Phase = RacePhase.Racing;
            OnPhaseChanged?.Invoke(Phase);
            RaceTime = 0f;
        }

        private void BuildParticipants()
        {
            _participants.Clear();
            int id = 0;
            if (playerCar != null)
                _participants.Add(new RaceParticipant { participantId = id++, displayName = "You", isPlayer = true, carTransform = playerCar, carRigidbody = playerCar.GetComponent<Rigidbody>(), distanceAlongTrack = 0f, currentLap = 1 });
            foreach (var rival in aiRivals)
            {
                if (rival == null) continue;
                _participants.Add(new RaceParticipant { participantId = id++, displayName = rival.RivalName, isPlayer = false, carTransform = rival.transform, carRigidbody = rival.GetComponent<Rigidbody>(), distanceAlongTrack = 0f, currentLap = 1 });
                rival.SetRaceContext(track, Rules, AIDifficultySettings.ForDifficulty(aiDifficulty));
            }
        }

        private void Update()
        {
            if (Phase != RacePhase.Racing) return;
            RaceTime += Time.deltaTime;
            UpdateProgress();
            UpdatePositions();
            CheckLapAndFinish();
            if (Rules.IsElimination) CheckElimination();
        }

        private void UpdateProgress()
        {
            foreach (var p in _participants)
            {
                if (p.carTransform == null || p.finished) continue;
                float d = track.GetClosestDistance(p.carTransform.position);
                if (d < p.distanceAlongTrack - track.TotalLength * 0.5f) p.currentLap++;
                else if (d > p.distanceAlongTrack + track.TotalLength * 0.5f && p.currentLap > 1) p.currentLap--;
                p.distanceAlongTrack = d;
                int cpCount = track.Checkpoints.Count;
                if (cpCount > 0)
                {
                    int expected = Mathf.FloorToInt(d / track.TotalLength * cpCount) % cpCount;
                    p.nextCheckpointIndex = (expected + 1) % cpCount;
                }
            }
        }

        private void UpdatePositions()
        {
            var ordered = _participants.Where(p => !p.eliminated).OrderByDescending(p => p.ProgressScore(track.TotalLength)).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].isPlayer && PlayerPosition != i + 1)
                {
                    PlayerPosition = i + 1;
                    OnPlayerPositionChanged?.Invoke(PlayerPosition);
                }
            }
        }

        private List<RaceParticipant> OrderedParticipants() => _participants.Where(p => !p.eliminated).OrderByDescending(p => p.ProgressScore(track.TotalLength)).ToList();

        private void CheckLapAndFinish()
        {
            var player = _participants.FirstOrDefault(p => p.isPlayer);
            if (player == null) return;
            if (player.currentLap != PlayerLap)
            {
                PlayerLap = player.currentLap;
                OnLapChanged?.Invoke(PlayerLap);
            }
            foreach (var p in _participants)
            {
                if (p.finished || p.eliminated) continue;
                bool done = raceType == RaceType.Sprint ? p.distanceAlongTrack >= track.TotalLength * 0.98f && p.currentLap >= 1 : p.currentLap > totalLaps;
                if (raceType == RaceType.Sprint) done = p.distanceAlongTrack >= track.TotalLength - 5f;
                if (!done) continue;
                p.finished = true;
                p.finishTime = RaceTime;
                OnParticipantFinished?.Invoke(p);
                if (p.isPlayer) FinishRaceForPlayer();
            }
            if (_participants.Count > 0 && _participants.All(p => p.finished || p.eliminated) && Phase == RacePhase.Racing)
                FinishRace();
        }

        private void CheckElimination()
        {
            var player = _participants.FirstOrDefault(p => p.isPlayer);
            if (player == null || _elimination == null) return;
            int eliminatedId = _elimination.CheckLapEnd(player.currentLap - 1, OrderedParticipants());
            if (eliminatedId < 0) return;
            var victim = _participants.FirstOrDefault(p => p.participantId == eliminatedId);
            if (victim != null) victim.eliminated = true;
            var rival = aiRivals.FirstOrDefault(r => r.ParticipantId == eliminatedId);
            if (rival != null) rival.Eliminate();
            OnEliminated?.Invoke(eliminatedId);
            Debug.Log($"[Race] Eliminated participant {eliminatedId} on lap {player.currentLap - 1}");
            if (victim != null && victim.isPlayer) FinishRace();
        }

        private void FinishRaceForPlayer()
        {
            _playerFinished = true;
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && finishClip != null) audio.PlaySFX(finishClip, 1f);
        }

        public void FinishRace()
        {
            if (Phase == RacePhase.Finished) return;
            Phase = RacePhase.Finished;
            OnPhaseChanged?.Invoke(Phase);
            var player = _participants.FirstOrDefault(p => p.isPlayer);
            int stars = PlayerPosition == 1 ? 3 : PlayerPosition <= 3 ? 2 : 1;
            int coins = PlayerPosition == 1 ? 800 : PlayerPosition <= 3 ? 500 : 250;
            if (ServiceLocator.TryGet<IEconomyService>(out var economy))
            {
                economy.AddCoins(coins, "race_" + trackInfo.trackId);
                economy.AddXp(100, "race_" + trackInfo.trackId);
            }
            if (ServiceLocator.TryGet<IAnalyticsService>(out var analytics))
                analytics.LogRaceEnd(trackInfo.trackId, PlayerPosition, stars, coins);
            PlayerPrefs.SetInt("race_last_position_" + trackInfo.trackId, PlayerPosition);
            PlayerPrefs.SetInt("race_last_stars_" + trackInfo.trackId, stars);
            PlayerPrefs.Save();
            Debug.Log($"[Race] Finished. Position {PlayerPosition}/{_participants.Count}, {stars} stars, +{coins} coins, time {RaceTime:F1}s");
            _ = LoadResultsAsync();
        }

        private async Task LoadResultsAsync()
        {
            await Task.Delay(1500);
            var stateMachine = FindObjectOfType<GameStateMachine>();
            if (stateMachine != null) await stateMachine.ChangeStateAsync(GameState.Results);
            else await SceneLoader.LoadSceneAsync("Results");
        }

        public void RegisterRival(AIRivalController rival)
        {
            if (rival != null && !aiRivals.Contains(rival)) aiRivals.Add(rival);
        }

        public void SetTrack(TrackInfo info, SplineTrack splineTrack)
        {
            trackInfo = info;
            track = splineTrack;
            totalLaps = info.lapCount;
            Rules = RaceTypeRules.For(raceType, totalLaps);
        }
    }
}
