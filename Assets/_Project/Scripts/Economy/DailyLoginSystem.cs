using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Economy
{
    public readonly struct DailyRewardClaimedEvent { public readonly int Day; public readonly int Streak; public readonly int Coins; public readonly int Tokens; public DailyRewardClaimedEvent(int d, int s, int c, int t) { Day = d; Streak = s; Coins = c; Tokens = t; } }

    [Serializable]
    public class DailyLoginSaveData
    {
        public int version = 1;
        public string lastClaimUtcDate = "";
        public int streak;
        public int bestStreak;
        public int totalClaims;
    }

    /// <summary>
    /// Module 10 - daily login. UTC date only, never local time, so changing
    /// the phone clock or timezone cannot farm rewards. Missing a day resets
    /// the streak to 1. Claiming twice on the same UTC day is rejected.
    /// </summary>
    public class DailyLoginSystem : MonoBehaviour
    {
        private static DailyLoginSystem _instance;
        public static DailyLoginSystem Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<DailyLoginSystem>();
                if (_instance == null)
                {
                    var go = new GameObject("DailyLoginSystem");
                    _instance = go.AddComponent<DailyLoginSystem>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public DailyLoginSaveData Data { get; private set; } = new DailyLoginSaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "daily_login_v1.json");

        private IEconomyService Economy
        {
            get { ServiceLocator.TryGet<IEconomyService>(out var e); return e; }
        }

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
                    var loaded = JsonUtility.FromJson<DailyLoginSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[DailyLogin] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[DailyLogin] Save failed: {e.Message}"); }
        }

        public static string TodayUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd");
        public static string YesterdayUtc() => DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");

        public bool CanClaimToday()
        {
            return Data.lastClaimUtcDate != TodayUtc();
        }

        public int CurrentStreakForToday()
        {
            if (!CanClaimToday()) return Data.streak;
            if (Data.lastClaimUtcDate == YesterdayUtc()) return Data.streak + 1;
            return 1;
        }

        public BalanceTables.DailyLoginReward GetTodayReward()
        {
            int day = CurrentStreakForToday();
            return BalanceTables.GetDailyLoginReward(day);
        }

        public bool ClaimDailyReward()
        {
            if (!CanClaimToday()) return false;
            int newStreak = CurrentStreakForToday();
            var reward = BalanceTables.GetDailyLoginReward(newStreak);
            var economy = Economy;
            if (economy == null) { Debug.LogError("[DailyLogin] Economy service not ready."); return false; }

            Data.streak = newStreak;
            Data.bestStreak = Math.Max(Data.bestStreak, newStreak);
            Data.totalClaims++;
            Data.lastClaimUtcDate = TodayUtc();
            Save();

            if (reward.Coins > 0) economy.AddCoins(reward.Coins, "daily_login");
            if (reward.Tokens > 0) economy.AddTokens(reward.Tokens, "daily_login");
            if (reward.Blueprints > 0 && !string.IsNullOrEmpty(reward.BlueprintCarId))
                ProgressionManager.Instance.AddBlueprints(reward.BlueprintCarId, reward.Blueprints, "daily_login");

            EventBus.Publish(new DailyRewardClaimedEvent(reward.Day, newStreak, reward.Coins, reward.Tokens));
            return true;
        }

        public async Task<bool> ClaimDailyRewardDoubledWithAdAsync()
        {
            if (!CanClaimToday()) return false;
            if (!ServiceLocator.TryGet<IAdsService>(out var ads)) return false;
            if (!FairEconomyGuard.Instance.CanWatchRewardedAd(out string reason))
            {
                Debug.Log($"[DailyLogin] Ad blocked: {reason}");
                return false;
            }
            bool watched = await ads.ShowRewardedAdAsync("daily_login_double");
            if (!watched) return false;
            FairEconomyGuard.Instance.RecordAdReward(0, 0);
            if (!ClaimDailyReward()) return false;
            var reward = BalanceTables.GetDailyLoginReward(Data.streak);
            var economy = Economy;
            if (economy != null && reward.Coins > 0) economy.AddCoins(reward.Coins, "daily_login_double_ad");
            return true;
        }

        public Dictionary<string, string> GetStatusForUi()
        {
            var reward = GetTodayReward();
            return new Dictionary<string, string>
            {
                { "canClaim", CanClaimToday().ToString() },
                { "streak", Data.streak.ToString() },
                { "todayDay", reward.Day.ToString() },
                { "todayCoins", reward.Coins.ToString() },
                { "todayTokens", reward.Tokens.ToString() },
                { "todayBlueprints", reward.Blueprints.ToString() },
            };
        }
    }
}
