using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Economy;

namespace DesiDrift.Multiplayer
{
    public enum RankedLeague { Bronze, Silver, Gold, Platinum, Diamond }
    public enum OnlineRaceState { Idle, Searching, InLobby, Countdown, Racing, Finished }

    [Serializable]
    public class RankedProfile
    {
        public string playerId = "";
        public int points;
        public int wins;
        public int races;
        public int bestPosition;
    }

    [Serializable]
    public class RemoteRacer
    {
        public string playerId;
        public string playerName;
        public string carId;
        public string characterId;
        public int rankedPoints;
        public float simulatedLatencyMs;
        public bool isBotStandIn;
    }

    [Serializable]
    public class LobbyData
    {
        public string lobbyId = "";
        public string trackId = "";
        public int maxPlayers = 8;
        public List<RemoteRacer> players = new List<RemoteRacer>();
        public string hostPlayerId = "";
    }

    public interface IOnlineRaceService
    {
        Task<LobbyData> FindMatchAsync(string trackId, string playerId, int rankedPoints);
        Task<LobbyData> CreateLobbyAsync(string trackId, string playerId);
        Task<bool> JoinLobbyAsync(string lobbyId, string playerId);
        Task LeaveLobbyAsync(string lobbyId, string playerId);
        Task<bool> SubmitRaceResultAsync(string lobbyId, string playerId, int position, float raceTime);
        bool IsConnected { get; }
    }

    /// <summary>
    /// Local simulation of the online service. No server, no package needed.
    /// It fills a lobby with 7 simulated rivals (named, with cars and ranked
    /// points), so the full lobby / countdown / results flow can be tested
    /// on device today. Replace this class with a Netcode or Photon adapter
    /// implementing the same interface when the backend is ready.
    /// </summary>
    public class LocalSimulationOnlineRaceService : IOnlineRaceService
    {
        public bool IsConnected => true;

        private static readonly string[] BotNames = new string[] { "ChaiKing", "DriftRani", "JugaadJi", "TurboTau", "BlossomBoy", "NitroNani", "PahadiRacer", "ReelRaja" };
        private static readonly string[] BotCars = new string[] { "hatch_desi_01", "rickshaw_racer_01", "thar_trail_01", "muscle_desi_01", "hatch_desi_01", "rickshaw_racer_01", "thar_trail_01", "muscle_desi_01" };

        public Task<LobbyData> FindMatchAsync(string trackId, string playerId, int rankedPoints)
        {
            var lobby = new LobbyData { lobbyId = Guid.NewGuid().ToString("N").Substring(0, 8), trackId = trackId, maxPlayers = 8, hostPlayerId = playerId };
            lobby.players.Add(new RemoteRacer { playerId = playerId, playerName = "You", carId = "hatch_desi_01", characterId = "chai_chacha", rankedPoints = rankedPoints, simulatedLatencyMs = 0f, isBotStandIn = false });
            var rng = new System.Random(trackId.GetHashCode() + rankedPoints);
            for (int i = 0; i < 7; i++)
            {
                lobby.players.Add(new RemoteRacer
                {
                    playerId = "sim_" + i,
                    playerName = BotNames[i % BotNames.Length],
                    carId = BotCars[i % BotCars.Length],
                    characterId = "chai_chacha",
                    rankedPoints = Math.Max(0, rankedPoints + rng.Next(-200, 201)),
                    simulatedLatencyMs = rng.Next(30, 120),
                    isBotStandIn = true,
                });
            }
            return Task.FromResult(lobby);
        }

        public Task<LobbyData> CreateLobbyAsync(string trackId, string playerId)
        {
            var lobby = new LobbyData { lobbyId = Guid.NewGuid().ToString("N").Substring(0, 8), trackId = trackId, maxPlayers = 8, hostPlayerId = playerId };
            lobby.players.Add(new RemoteRacer { playerId = playerId, playerName = "You", carId = "hatch_desi_01", characterId = "chai_chacha", rankedPoints = 0, simulatedLatencyMs = 0f, isBotStandIn = false });
            return Task.FromResult(lobby);
        }

        public Task<bool> JoinLobbyAsync(string lobbyId, string playerId) => Task.FromResult(true);
        public Task LeaveLobbyAsync(string lobbyId, string playerId) => Task.CompletedTask;
        public Task<bool> SubmitRaceResultAsync(string lobbyId, string playerId, int position, float raceTime) => Task.FromResult(true);
    }

#if UNITY_NETCODE
    // Netcode for GameObjects adapter. Only compiled when the Netcode package
    // is installed and UNITY_NETCODE is defined in Player Settings. The
    // manager below never references Netcode types directly, so the project
    // compiles with or without the package.
    public class NetcodeOnlineRaceService : IOnlineRaceService
    {
        public bool IsConnected => Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsConnectedClient;
        public Task<LobbyData> FindMatchAsync(string trackId, string playerId, int rankedPoints)
        {
            var lobby = new LobbyData { lobbyId = "netcode_" + trackId, trackId = trackId, maxPlayers = 8, hostPlayerId = playerId };
            lobby.players.Add(new RemoteRacer { playerId = playerId, playerName = "You", carId = "hatch_desi_01", characterId = "chai_chacha", rankedPoints = rankedPoints });
            return Task.FromResult(lobby);
        }
        public Task<LobbyData> CreateLobbyAsync(string trackId, string playerId) => FindMatchAsync(trackId, playerId, 0);
        public Task<bool> JoinLobbyAsync(string lobbyId, string playerId) => Task.FromResult(IsConnected);
        public Task LeaveLobbyAsync(string lobbyId, string playerId) { Unity.Netcode.NetworkManager.Singleton?.Shutdown(); return Task.CompletedTask; }
        public Task<bool> SubmitRaceResultAsync(string lobbyId, string playerId, int position, float raceTime) => Task.FromResult(true);
    }
#endif

    /// <summary>
    /// Module 11 Phase 2 - online races, up to 8 players. Primary transport
    /// is Unity Netcode for GameObjects (see NetcodeOnlineRaceService above,
    /// compiled only with UNITY_NETCODE). Photon Fusion is the documented
    /// alternative in the README; both implement IOnlineRaceService, so the
    /// game code does not change when the transport changes. Until a backend
    /// exists, LocalSimulationOnlineRaceService runs the whole flow locally.
    /// </summary>
    public class OnlineRaceManager : MonoBehaviour
    {
        private static OnlineRaceManager _instance;
        public static OnlineRaceManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<OnlineRaceManager>();
                if (_instance == null)
                {
                    var go = new GameObject("OnlineRaceManager");
                    _instance = go.AddComponent<OnlineRaceManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public OnlineRaceState State { get; private set; } = OnlineRaceState.Idle;
        public LobbyData CurrentLobby { get; private set; }
        public RankedProfile Ranked { get; private set; } = new RankedProfile();
        public IOnlineRaceService Service { get; set; }

        public event Action<LobbyData> OnLobbyUpdated;
        public event Action<OnlineRaceState> OnStateChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Service = new LocalSimulationOnlineRaceService();
            LoadRankedProfile();
        }

        private string RankedPath => System.IO.Path.Combine(Application.persistentDataPath, "ranked_v1.json");

        private void LoadRankedProfile()
        {
            try
            {
                if (System.IO.File.Exists(RankedPath))
                {
                    var loaded = JsonUtility.FromJson<RankedProfile>(System.IO.File.ReadAllText(RankedPath));
                    if (loaded != null) Ranked = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Online] Ranked load failed: {e.Message}"); }
            if (string.IsNullOrEmpty(Ranked.playerId)) Ranked.playerId = Guid.NewGuid().ToString("N").Substring(0, 12);
        }

        private void SaveRankedProfile()
        {
            try { System.IO.File.WriteAllText(RankedPath, JsonUtility.ToJson(Ranked, true)); }
            catch (Exception e) { Debug.LogWarning($"[Online] Ranked save failed: {e.Message}"); }
        }

        public RankedLeague GetLeague(int points)
        {
            RankedLeague league = RankedLeague.Bronze;
            foreach (var t in BalanceTables.LeagueThresholds)
            {
                if (points < t.MinPoints) break;
                league = (RankedLeague)Enum.Parse(typeof(RankedLeague), t.League);
            }
            return league;
        }

        public RankedLeague CurrentLeague => GetLeague(Ranked.points);

        public int PointsToNextLeague()
        {
            foreach (var t in BalanceTables.LeagueThresholds)
            {
                if (Ranked.points < t.MinPoints) return t.MinPoints - Ranked.points;
            }
            return 0;
        }

        private void SetState(OnlineRaceState state)
        {
            State = state;
            OnStateChanged?.Invoke(state);
        }

        public async Task<LobbyData> FindMatchAsync(string trackId)
        {
            SetState(OnlineRaceState.Searching);
            var lobby = await Service.FindMatchAsync(trackId, Ranked.playerId, Ranked.points);
            CurrentLobby = lobby;
            SetState(OnlineRaceState.InLobby);
            OnLobbyUpdated?.Invoke(lobby);
            return lobby;
        }

        public async Task<LobbyData> CreateLobbyAsync(string trackId)
        {
            var lobby = await Service.CreateLobbyAsync(trackId, Ranked.playerId);
            CurrentLobby = lobby;
            SetState(OnlineRaceState.InLobby);
            OnLobbyUpdated?.Invoke(lobby);
            return lobby;
        }

        public async Task<bool> JoinLobbyAsync(string lobbyId)
        {
            bool ok = await Service.JoinLobbyAsync(lobbyId, Ranked.playerId);
            if (ok) SetState(OnlineRaceState.InLobby);
            return ok;
        }

        public async Task LeaveLobbyAsync()
        {
            if (CurrentLobby != null) await Service.LeaveLobbyAsync(CurrentLobby.lobbyId, Ranked.playerId);
            CurrentLobby = null;
            SetState(OnlineRaceState.Idle);
        }

        public void StartCountdown()
        {
            if (State != OnlineRaceState.InLobby) return;
            SetState(OnlineRaceState.Countdown);
        }

        public void StartRace()
        {
            if (State != OnlineRaceState.Countdown && State != OnlineRaceState.InLobby) return;
            SetState(OnlineRaceState.Racing);
        }

        public async Task<int> SubmitResultAsync(int position, float raceTime)
        {
            if (CurrentLobby == null) return 0;
            bool ok = await Service.SubmitRaceResultAsync(CurrentLobby.lobbyId, Ranked.playerId, position, raceTime);
            if (!ok) return 0;
            int pointsDelta = PointsForPosition(position);
            Ranked.points = Math.Max(0, Ranked.points + pointsDelta);
            Ranked.races++;
            if (position == 1) Ranked.wins++;
            Ranked.bestPosition = Ranked.races == 1 ? position : Math.Min(Ranked.bestPosition, position);
            SaveRankedProfile();
            SetState(OnlineRaceState.Finished);
            return pointsDelta;
        }

        public static int PointsForPosition(int position)
        {
            switch (position)
            {
                case 1: return 40;
                case 2: return 30;
                case 3: return 22;
                case 4: return 15;
                case 5: return 8;
                case 6: return 2;
                case 7: return -5;
                default: return -10;
            }
        }

        public List<RemoteRacer> GetLobbyPlayersSortedByPoints()
        {
            if (CurrentLobby == null) return new List<RemoteRacer>();
            return CurrentLobby.players.OrderByDescending(p => p.rankedPoints).ToList();
        }
    }
}
