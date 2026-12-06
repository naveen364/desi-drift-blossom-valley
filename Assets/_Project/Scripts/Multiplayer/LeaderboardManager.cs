using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace DesiDrift.Multiplayer
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string playerId;
        public string playerName;
        public float bestTime;
        public string trackId;
        public string carId;
        public int rankedPoints;
        public string recordedUtc;
        public bool isFriend;
    }

    [Serializable]
    public class LeaderboardSaveData
    {
        public int version = 1;
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }

    public interface ILeaderboardCloudProvider
    {
        Task<bool> UploadEntryAsync(LeaderboardEntry entry);
        Task<List<LeaderboardEntry>> DownloadTopAsync(string trackId, int count);
    }

    /// <summary>
    /// Local leaderboard provider. Same interface as a real backend, so the
    /// manager never changes when cloud leaderboards are added.
    /// </summary>
    public class LocalLeaderboardProvider : ILeaderboardCloudProvider
    {
        public Task<bool> UploadEntryAsync(LeaderboardEntry entry) => Task.FromResult(true);
        public Task<List<LeaderboardEntry>> DownloadTopAsync(string trackId, int count) => Task.FromResult(new List<LeaderboardEntry>());
    }

    /// <summary>
    /// Module 11 - leaderboards. Local top 100 per track, kept sorted by
    /// time, with a weekly UTC reset. Friends-only view filters by friend
    /// ids supplied by FriendSystem. Cloud upload is a stub that always
    /// succeeds locally and never blocks the game.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        private static LeaderboardManager _instance;
        public static LeaderboardManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<LeaderboardManager>();
                if (_instance == null)
                {
                    var go = new GameObject("LeaderboardManager");
                    _instance = go.AddComponent<LeaderboardManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ILeaderboardCloudProvider CloudProvider { get; set; } = new LocalLeaderboardProvider();
        public LeaderboardSaveData Data { get; private set; } = new LeaderboardSaveData();

        private string SavePath => Path.Combine(Application.persistentDataPath, "leaderboard_v1.json");
        private const int MaxEntriesPerTrack = 100;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<LeaderboardSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Leaderboard] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[Leaderboard] Save failed: {e.Message}"); }
        }

        public bool AddEntry(LeaderboardEntry entry)
        {
            if (entry == null || entry.bestTime <= 0f) return false;
            if (!AntiCheatBasics.ValidateLapTime(entry.trackId, entry.bestTime, out _)) return false;
            var existing = Data.entries.FirstOrDefault(e => e.playerId == entry.playerId && e.trackId == entry.trackId);
            if (existing != null)
            {
                if (entry.bestTime >= existing.bestTime) return false;
                existing.bestTime = entry.bestTime;
                existing.carId = entry.carId;
                existing.recordedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            }
            else
            {
                entry.recordedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                Data.entries.Add(entry);
            }
            var trackEntries = Data.entries.Where(e => e.trackId == entry.trackId).OrderBy(e => e.bestTime).ToList();
            if (trackEntries.Count > MaxEntriesPerTrack)
            {
                var worst = trackEntries[MaxEntriesPerTrack];
                Data.entries.RemoveAll(e => e.trackId == entry.trackId && e.bestTime >= worst.bestTime && e.playerId != entry.playerId);
            }
            Save();
            _ = CloudProvider.UploadEntryAsync(entry);
            return true;
        }

        public List<LeaderboardEntry> GetTop(string trackId, int count = 10)
        {
            return Data.entries.Where(e => e.trackId == trackId).OrderBy(e => e.bestTime).Take(count).ToList();
        }

        public int GetRankForPlayer(string trackId, string playerId)
        {
            var sorted = Data.entries.Where(e => e.trackId == trackId).OrderBy(e => e.bestTime).ToList();
            for (int i = 0; i < sorted.Count; i++)
                if (sorted[i].playerId == playerId) return i + 1;
            return -1;
        }

        public List<LeaderboardEntry> GetFriendsLeaderboard(string trackId, List<string> friendIds, string playerId)
        {
            var allowed = new HashSet<string>(friendIds ?? new List<string>()) { playerId };
            return Data.entries.Where(e => e.trackId == trackId && allowed.Contains(e.playerId)).OrderBy(e => e.bestTime).ToList();
        }

        public async Task<List<LeaderboardEntry>> GetTopFromCloudAsync(string trackId, int count = 10)
        {
            var cloud = await CloudProvider.DownloadTopAsync(trackId, count);
            if (cloud != null && cloud.Count > 0) return cloud.OrderBy(e => e.bestTime).Take(count).ToList();
            return GetTop(trackId, count);
        }

        public static string CurrentWeekKey()
        {
            var now = DateTime.UtcNow;
            int dayOfYear = now.DayOfYear;
            int week = (dayOfYear - 1) / 7 + 1;
            return $"{now.Year}-W{week:00}";
        }

        public void ResetWeeklyIfNeeded(string lastWeekKey, Action onReset)
        {
            if (lastWeekKey == CurrentWeekKey()) return;
            Data.entries.Clear();
            Save();
            onReset?.Invoke();
        }
    }
}
