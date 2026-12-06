using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Economy
{
    /// <summary>
    /// Module 10 - fair-economy enforcement. Every purchase / ad reward /
    /// race reward passes through here. Premium currency can speed up
    /// blueprint earning, it can never buy star 4-5, an S-class unlock, or
    /// unlimited power. Daily caps reset on UTC date change.
    /// </summary>
    [Serializable]
    public class FairEconomyDayRecord
    {
        public string utcDate = "";
        public int rewardedAdsWatched;
        public int adCoinsEarned;
        public int adTokensEarned;
        public int blueprintsBought;
        public int rewardedRaces;
        public int tokenPurchases;
    }

    [Serializable]
    public class FairEconomySave
    {
        public List<FairEconomyDayRecord> days = new List<FairEconomyDayRecord>();
    }

    public class FairEconomyGuard : MonoBehaviour
    {
        private static FairEconomyGuard _instance;
        public static FairEconomyGuard Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<FairEconomyGuard>();
                if (_instance == null)
                {
                    var go = new GameObject("FairEconomyGuard");
                    _instance = go.AddComponent<FairEconomyGuard>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private FairEconomySave _save = new FairEconomySave();
        private string SavePath => Path.Combine(Application.persistentDataPath, "fair_economy_v1.json");

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        public static string TodayUtc() => DateTime.UtcNow.ToString("yyyy-MM-dd");

        private FairEconomyDayRecord TodayRecord()
        {
            string today = TodayUtc();
            foreach (var d in _save.days)
                if (d.utcDate == today) return d;
            var rec = new FairEconomyDayRecord { utcDate = today };
            _save.days.Add(rec);
            if (_save.days.Count > 14) _save.days.RemoveAt(0);
            Save();
            return rec;
        }

        private void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<FairEconomySave>(File.ReadAllText(SavePath));
                    if (loaded != null) _save = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[FairEconomy] Load failed: {e.Message}"); }
        }

        private void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"[FairEconomy] Save failed: {e.Message}"); }
        }

        // Stars 1-3 may be bought with tokens as a shortcut; 4-5 need blueprints earned in races.
        public bool CanBuyStarWithTokens(int targetStar, out string reason)
        {
            if (targetStar > BalanceTables.MaxStarsBuyableWithTokens)
            {
                reason = $"Star {targetStar} cannot be bought with Chai Tokens. Earn blueprints in races to reach star {targetStar}.";
                return false;
            }
            reason = "";
            return true;
        }

        public bool CanUnlockCarWithTokens(string carClass, out string reason)
        {
            if (carClass == "S" || carClass == "A")
            {
                reason = $"Class {carClass} cars unlock only with blueprints earned in races and events, never with tokens alone.";
                return false;
            }
            reason = "";
            return true;
        }

        public bool CanWatchRewardedAd(out string reason)
        {
            var today = TodayRecord();
            if (today.rewardedAdsWatched >= BalanceTables.MaxRewardedAdsPerDay)
            {
                reason = "Daily rewarded-ad limit reached. Come back tomorrow.";
                return false;
            }
            reason = "";
            return true;
        }

        public bool CanEarnAdCoins(int amount, out string reason)
        {
            var today = TodayRecord();
            if (today.adCoinsEarned + amount > BalanceTables.MaxAdCoinRewardPerDay)
            {
                reason = "Daily ad coin cap reached.";
                return false;
            }
            reason = "";
            return true;
        }

        public int RemainingAdCoinsToday()
        {
            var today = TodayRecord();
            return Math.Max(0, BalanceTables.MaxAdCoinRewardPerDay - today.adCoinsEarned);
        }

        public int RemainingRewardedAdsToday()
        {
            var today = TodayRecord();
            return Math.Max(0, BalanceTables.MaxRewardedAdsPerDay - today.rewardedAdsWatched);
        }

        public void RecordAdReward(int coins, int tokens)
        {
            var today = TodayRecord();
            today.rewardedAdsWatched++;
            today.adCoinsEarned += coins;
            today.adTokensEarned += tokens;
            Save();
        }

        public bool CanBuyBlueprints(int count, out string reason)
        {
            var today = TodayRecord();
            if (today.blueprintsBought + count > BalanceTables.MaxBlueprintsBoughtPerDay)
            {
                reason = $"You can buy at most {BalanceTables.MaxBlueprintsBoughtPerDay} blueprints per day. Race to earn more.";
                return false;
            }
            reason = "";
            return true;
        }

        public void RecordBlueprintPurchase(int count)
        {
            var today = TodayRecord();
            today.blueprintsBought += count;
            Save();
        }

        public bool CanEarnRaceReward(out string reason)
        {
            var today = TodayRecord();
            if (today.rewardedRaces >= BalanceTables.MaxRewardedRacesPerDay)
            {
                reason = "Daily rewarded-race limit reached. Further races still give XP and practice, but no coins.";
                return false;
            }
            reason = "";
            return true;
        }

        public void RecordRewardedRace()
        {
            var today = TodayRecord();
            today.rewardedRaces++;
            Save();
        }

        public int RemainingRewardedRacesToday()
        {
            var today = TodayRecord();
            return Math.Max(0, BalanceTables.MaxRewardedRacesPerDay - today.rewardedRaces);
        }

        // A race reward is only valid if it matches the balance table for that position.
        public bool ValidateRaceReward(int position, int coinsClaimed, int xpClaimed, out string reason)
        {
            var expected = BalanceTables.GetRaceReward(position);
            if (coinsClaimed > expected.Coins + BalanceTables.StarBonusCoins + BalanceTables.WinStreakBonusCoins + 200)
            {
                reason = $"Coins claimed ({coinsClaimed}) exceed the maximum for position {position}.";
                return false;
            }
            if (xpClaimed > expected.Xp + BalanceTables.StarBonusXp + 100)
            {
                reason = $"XP claimed ({xpClaimed}) exceeds the maximum for position {position}.";
                return false;
            }
            reason = "";
            return true;
        }
    }
}
