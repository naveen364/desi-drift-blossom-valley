using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DesiDrift.Career;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Modes
{
    public enum GameMode
    {
        Career,
        QuickRace,
        Elimination,
        TimeTrial,
        TakedownChallenge,
        DriftChallenge,
        CarHunt,
        DailyEvent,
        LimitedTimeEvent
    }

    [Serializable]
    public struct RaceConfig
    {
        public GameMode mode;
        public RaceEventData careerEvent;
        public TrackData track;
        public CarData playerCar;
        public int opponentCount;
        public int laps;
        public float targetTimeSeconds;
        public int takedownTarget;
        public int driftTarget;
        public string carHuntTargetCarId;
        public string dailyEventId;
        public bool isBossRace;
    }

    /// <summary>
    /// Everything a race needs to start, carried between scenes without a
    /// MonoBehaviour reference. Set by GameModeManager, read by the Race
    /// scene (Module 7) and by ResultsScreen.
    /// </summary>
    public static class RaceSetup
    {
        public static RaceConfig Current;
        public static RaceResult LastResult;
        public static bool HasSetup;
    }

    [Serializable]
    public struct RaceResult
    {
        public GameMode mode;
        public string eventId;
        public string trackId;
        public int finishPosition;
        public int totalRacers;
        public bool finished;
        public float raceTimeSeconds;
        public int takedowns;
        public int driftScore;
        public int nearMisses;
        public int stars;
        public int coinsEarned;
        public int xpEarned;
        public List<Reward> rewards;
        public bool carHuntWon;
        public string carHuntWonCarId;
    }

    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        [Header("Content (assign in inspector)")]
        [SerializeField] private List<TrackData> allTracks = new List<TrackData>();
        [SerializeField] private List<CarData> allCars = new List<CarData>();
        [SerializeField] private TrackData defaultTrack;

        public IReadOnlyList<TrackData> AllTracks => allTracks;
        public IReadOnlyList<CarData> AllCars => allCars;

        private ISaveService _save;
        private IEconomyService _economy;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            ServiceLocator.TryGet(out _economy);
        }

        // ---------- Entry points ----------
        public void StartCareerEvent(RaceEventData ev)
        {
            if (ev == null) return;
            var car = GetSelectedCar();
            if (car != null && CareerManager.Instance != null && !CareerManager.Instance.MeetsClassRestriction(ev, car))
            {
                UIManagerBridge.ShowToast($"Needs Class {ev.requiredClass}–{ev.maxClass} car");
                return;
            }
            if (_economy != null && ev.entryCostCoins > 0 && !_economy.SpendCoins(ev.entryCostCoins, "career_entry")) return;
            var config = new RaceConfig
            {
                mode = GameMode.Career,
                careerEvent = ev,
                track = ev.track ?? defaultTrack,
                playerCar = car,
                opponentCount = ev.opponentCount,
                laps = ev.track != null ? ev.track.lapCount : 2,
                isBossRace = ev.isBossRace
            };
            Launch(config);
        }

        public void StartQuickRace(TrackData track = null)
        {
            Launch(new RaceConfig
            {
                mode = GameMode.QuickRace,
                track = track ?? PickRandomTrack(),
                playerCar = GetSelectedCar(),
                opponentCount = 7,
                laps = 2
            });
        }

        public void StartElimination(TrackData track = null)
        {
            Launch(new RaceConfig
            {
                mode = GameMode.Elimination,
                track = track ?? PickRandomTrack(),
                playerCar = GetSelectedCar(),
                opponentCount = 7,
                laps = 3
            });
        }

        public void StartTimeTrial(TrackData track = null)
        {
            var t = track ?? PickRandomTrack();
            Launch(new RaceConfig
            {
                mode = GameMode.TimeTrial,
                track = t,
                playerCar = GetSelectedCar(),
                opponentCount = 0,
                laps = 1,
                targetTimeSeconds = t != null ? t.lengthKm * 45f : 150f
            });
        }

        public void StartTakedownChallenge(TrackData track = null)
        {
            Launch(new RaceConfig
            {
                mode = GameMode.TakedownChallenge,
                track = track ?? PickRandomTrack(),
                playerCar = GetSelectedCar(),
                opponentCount = 7,
                laps = 2,
                takedownTarget = 5
            });
        }

        public void StartDriftChallenge(TrackData track = null)
        {
            Launch(new RaceConfig
            {
                mode = GameMode.DriftChallenge,
                track = track ?? PickRandomTrack(),
                playerCar = GetSelectedCar(),
                opponentCount = 0,
                laps = 2,
                driftTarget = 15000
            });
        }

        /// <summary>
        /// Car Hunt: beat the target car (it races as the lead rival) to win
        /// that car. Losing costs nothing except the entry fee already paid.
        /// </summary>
        public void StartCarHunt(string targetCarId, TrackData track = null)
        {
            var target = allCars.FirstOrDefault(c => c.carId == targetCarId);
            if (target == null) return;
            Launch(new RaceConfig
            {
                mode = GameMode.CarHunt,
                track = track ?? PickRandomTrack(),
                playerCar = GetSelectedCar(),
                opponentCount = 7,
                laps = 2,
                carHuntTargetCarId = targetCarId
            });
        }

        public void StartDailyEvent(DailyEvent daily)
        {
            if (daily == null) return;
            Launch(new RaceConfig
            {
                mode = GameMode.DailyEvent,
                track = daily.track,
                playerCar = GetSelectedCar(),
                opponentCount = daily.opponentCount,
                laps = 2,
                dailyEventId = daily.eventId
            });
        }

        public void StartLimitedTimeEvent(LimitedTimeEvent limited)
        {
            if (limited == null || !limited.IsActive(DateTime.UtcNow)) return;
            Launch(new RaceConfig
            {
                mode = GameMode.LimitedTimeEvent,
                track = limited.track,
                playerCar = GetSelectedCar(),
                opponentCount = limited.opponentCount,
                laps = 2,
                dailyEventId = limited.eventId
            });
        }

        // ---------- Result handling (called by the Race scene at the finish) ----------
        public RaceResult SubmitResult(RaceResult result)
        {
            result.rewards = new List<Reward>();
            var rewards = RewardsManager.Instance;
            var career = CareerManager.Instance;
            var pass = SeasonPassManager.Instance;

            if (result.mode == GameMode.Career && result.careerEventId(out var ev) && career != null)
            {
                int oldStars = career.GetStars(ev.eventId);
                result.stars = career.CompleteEvent(ev, result.finishPosition, result.finished, result.raceTimeSeconds, result.takedowns, result.driftScore);
                bool improved = result.stars > oldStars;
                result.rewards = result.finished && rewards != null
                    ? rewards.GrantRaceRewards(ev, result.finishPosition, result.stars, improved)
                    : result.rewards;
            }
            else if (result.finished)
            {
                result.stars = result.finishPosition <= 1 ? 3 : result.finishPosition <= 3 ? 2 : 1;
                if (rewards != null) result.rewards = rewards.GrantModeRewards(result.mode.ToString(), result.driftScore + result.takedowns * 500, result.finishPosition);
            }
            else
            {
                result.stars = 0;
            }

            if (result.mode == GameMode.CarHunt && result.finished && result.finishPosition == 1 && !string.IsNullOrEmpty(result.carHuntWonCarId))
            {
                result.carHuntWon = true;
                _economy?.UnlockCar(result.carHuntWonCarId);
                result.rewards.Add(new Reward(RewardType.CarUnlock, result.carHuntWonCarId, 1, $"Won {result.carHuntWonCarId}!"));
            }

            result.coinsEarned = result.rewards.Where(r => r.type == RewardType.Coins).Sum(r => r.amount);
            result.xpEarned = result.rewards.Where(r => r.type == RewardType.Xp).Sum(r => r.amount);
            pass?.AddSeasonXp(result.xpEarned);
            RaceSetup.LastResult = result;
            GameManager.Instance?.StateMachine.ChangeState(GameState.Results);
            return result;
        }

        // ---------- Helpers ----------
        public TrackData PickRandomTrack()
        {
            if (allTracks == null || allTracks.Count == 0) return defaultTrack;
            var unlocked = allTracks.Where(t => _save == null || _save.Data.unlockedTrackIds.Contains(t.trackId)).ToList();
            var pool = unlocked.Count > 0 ? unlocked : allTracks;
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        public CarData GetSelectedCar()
        {
            if (_save == null) ServiceLocator.TryGet(out _save);
            string id = _save?.Data.selectedCarId;
            return allCars.FirstOrDefault(c => c.carId == id) ?? allCars.FirstOrDefault();
        }

        public List<CarData> GetCarHuntTargets()
        {
            if (_economy == null) ServiceLocator.TryGet(out _economy);
            return allCars.Where(c => c != null && !_economy.OwnsCar(c.carId) && c.priceCoins > 0).ToList();
        }

        public static string ModeDisplayName(GameMode mode) => mode switch
        {
            GameMode.Career => "Career",
            GameMode.QuickRace => "Quick Race",
            GameMode.Elimination => "Elimination",
            GameMode.TimeTrial => "Time Trial",
            GameMode.TakedownChallenge => "Takedown Challenge",
            GameMode.DriftChallenge => "Drift Challenge",
            GameMode.CarHunt => "Car Hunt",
            GameMode.DailyEvent => "Daily Event",
            GameMode.LimitedTimeEvent => "Limited-Time Event",
            _ => mode.ToString()
        };

        private void Launch(RaceConfig config)
        {
            RaceSetup.Current = config;
            RaceSetup.HasSetup = true;
            ServiceLocator.TryGet<IAnalyticsService>(out var analytics);
            analytics?.LogRaceStart(config.track != null ? config.track.trackId : "unknown", config.playerCar != null ? config.playerCar.carId : "unknown");
            GameManager.Instance?.StateMachine.ChangeState(GameState.PreRace);
        }
    }

    internal static class RaceResultExtensions
    {
        public static bool careerEventId(this RaceResult result, out RaceEventData ev)
        {
            ev = null;
            if (string.IsNullOrEmpty(result.eventId)) return false;
            ev = CareerManager.Instance?.GetEvent(result.eventId);
            return ev != null;
        }
    }

    internal static class UIManagerBridge
    {
        public static void ShowToast(string message)
        {
            if (DesiDrift.UI.UIManager.Instance != null) DesiDrift.UI.UIManager.Instance.ShowToast(message);
            else Debug.Log($"[Toast] {message}");
        }
    }
}
