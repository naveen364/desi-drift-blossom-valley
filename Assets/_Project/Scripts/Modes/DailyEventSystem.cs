using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DesiDrift.Data;
using DesiDrift.Modes;

namespace DesiDrift.Career
{
    [Serializable]
    public class DailyEvent
    {
        public string eventId;
        public string displayName;
        public GameMode mode;
        public TrackData track;
        public int opponentCount = 7;
        public int rewardCoins = 1000;
        public int rewardTokens = 5;
        public DateTime dateUtc;
    }

    [Serializable]
    public class LimitedTimeEvent
    {
        public string eventId;
        public string displayName;
        public GameMode mode;
        public TrackData track;
        public int opponentCount = 7;
        public int rewardCoins = 5000;
        public int rewardTokens = 25;
        public DateTime startUtc;
        public DateTime endUtc;

        public bool IsActive(DateTime utcNow) => utcNow >= startUtc && utcNow <= endUtc;
        public TimeSpan TimeRemaining(DateTime utcNow) => endUtc - utcNow > TimeSpan.Zero ? endUtc - utcNow : TimeSpan.Zero;
    }

    /// <summary>
    /// Daily events rotate deterministically from the UTC date, so every
    /// player gets the same three events on the same day and no server is
    /// needed. Limited-time events are a fixed authored calendar; new ones
    /// are added by adding entries to BuildLimitedTimeCalendar().
    /// </summary>
    public class DailyEventSystem : MonoBehaviour
    {
        public static DailyEventSystem Instance { get; private set; }

        [SerializeField] private List<TrackData> allTracks = new List<TrackData>();

        private List<LimitedTimeEvent> _limitedEvents = new List<LimitedTimeEvent>();
        private readonly HashSet<string> _completedDailyIds = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _limitedEvents = BuildLimitedTimeCalendar();
            LoadCompleted();
        }

        public List<DailyEvent> GetTodaysEvents(DateTime? utcNow = null)
        {
            var date = (utcNow ?? DateTime.UtcNow).Date;
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var rng = new System.Random(seed);
            var tracks = allTracks.Count > 0 ? allTracks : new List<TrackData>();
            var modes = new[] { GameMode.QuickRace, GameMode.Elimination, GameMode.TakedownChallenge };
            var events = new List<DailyEvent>();
            for (int i = 0; i < 3; i++)
            {
                var mode = modes[rng.Next(modes.Length)];
                events.Add(new DailyEvent
                {
                    eventId = $"daily_{date:yyyyMMdd}_{i}",
                    displayName = mode switch
                    {
                        GameMode.Elimination => "Daily Elimination",
                        GameMode.TakedownChallenge => "Daily Takedown",
                        _ => "Daily Sprint"
                    },
                    mode = mode,
                    track = tracks.Count > 0 ? tracks[rng.Next(tracks.Count)] : null,
                    opponentCount = 7,
                    rewardCoins = 800 + i * 400,
                    rewardTokens = i == 2 ? 10 : 5,
                    dateUtc = date
                });
            }
            return events;
        }

        public bool IsDailyCompleted(string eventId) => _completedDailyIds.Contains(eventId);

        public void MarkDailyCompleted(string eventId)
        {
            _completedDailyIds.Add(eventId);
            PlayerPrefs.SetString("daily_completed", string.Join(",", _completedDailyIds));
            PlayerPrefs.Save();
        }

        public List<LimitedTimeEvent> GetActiveLimitedEvents(DateTime? utcNow = null)
        {
            var now = utcNow ?? DateTime.UtcNow;
            return _limitedEvents.Where(e => e.IsActive(now)).ToList();
        }

        public LimitedTimeEvent GetNextLimitedEvent(DateTime? utcNow = null)
        {
            var now = utcNow ?? DateTime.UtcNow;
            return _limitedEvents.Where(e => e.startUtc > now).OrderBy(e => e.startUtc).FirstOrDefault();
        }

        private static List<LimitedTimeEvent> BuildLimitedTimeCalendar()
        {
            return new List<LimitedTimeEvent>
            {
                new LimitedTimeEvent
                {
                    eventId = "lte_blossom_festival",
                    displayName = "Blossom Festival Cup",
                    mode = GameMode.QuickRace,
                    opponentCount = 7,
                    rewardCoins = 5000,
                    rewardTokens = 25,
                    startUtc = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc),
                    endUtc = new DateTime(2026, 12, 13, 23, 59, 59, DateTimeKind.Utc)
                },
                new LimitedTimeEvent
                {
                    eventId = "lte_chai_week",
                    displayName = "Chai Week Takedown",
                    mode = GameMode.TakedownChallenge,
                    opponentCount = 7,
                    rewardCoins = 7500,
                    rewardTokens = 40,
                    startUtc = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc),
                    endUtc = new DateTime(2026, 12, 21, 23, 59, 59, DateTimeKind.Utc)
                },
                new LimitedTimeEvent
                {
                    eventId = "lte_new_year_drift",
                    displayName = "New Year Drift Jam",
                    mode = GameMode.DriftChallenge,
                    opponentCount = 0,
                    rewardCoins = 10000,
                    rewardTokens = 50,
                    startUtc = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc),
                    endUtc = new DateTime(2027, 1, 4, 23, 59, 59, DateTimeKind.Utc)
                }
            };
        }

        private void LoadCompleted()
        {
            var raw = PlayerPrefs.GetString("daily_completed", "");
            if (string.IsNullOrEmpty(raw)) return;
            foreach (var id in raw.Split(',')) if (!string.IsNullOrEmpty(id)) _completedDailyIds.Add(id);
        }
    }
}
