using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Economy
{
    public readonly struct SeasonPassTierClaimedEvent { public readonly int Tier; public readonly bool Premium; public SeasonPassTierClaimedEvent(int t, bool p) { Tier = t; Premium = p; } }

    [Serializable]
    public class SeasonPassSaveData
    {
        public int version = 1;
        public string seasonId = BalanceTables.SeasonPassId;
        public int seasonXp;
        public bool premiumOwned;
        public List<int> claimedFreeTiers = new List<int>();
        public List<int> claimedPremiumTiers = new List<int>();
        public string seasonEndUtc = "";
    }

    /// <summary>
    /// Module 10 - season pass, 30 tiers, free track for everyone and a
    /// premium track that never gates a car behind pay-only progression:
    /// every premium-track car also appears as a blueprint reward elsewhere.
    /// Season XP comes from races and daily play, never from direct purchase.
    /// </summary>
    public class SeasonPassManager : MonoBehaviour
    {
        private static SeasonPassManager _instance;
        public static SeasonPassManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<SeasonPassManager>();
                if (_instance == null)
                {
                    var go = new GameObject("SeasonPassManager");
                    _instance = go.AddComponent<SeasonPassManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public SeasonPassSaveData Data { get; private set; } = new SeasonPassSaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "season_pass_v1.json");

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
            if (string.IsNullOrEmpty(Data.seasonEndUtc))
            {
                Data.seasonEndUtc = DateTime.UtcNow.AddDays(45).ToString("yyyy-MM-dd");
                Save();
            }
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<SeasonPassSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null && loaded.seasonId == BalanceTables.SeasonPassId) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[SeasonPass] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[SeasonPass] Save failed: {e.Message}"); }
        }

        public bool IsSeasonActive()
        {
            if (!DateTime.TryParse(Data.seasonEndUtc, out var end)) return true;
            return DateTime.UtcNow.Date <= end.Date;
        }

        public int DaysRemaining()
        {
            if (!DateTime.TryParse(Data.seasonEndUtc, out var end)) return 45;
            return Math.Max(0, (end.Date - DateTime.UtcNow.Date).Days);
        }

        public int CurrentTier => Math.Min(BalanceTables.SeasonPassTierCount, Data.seasonXp / BalanceTables.SeasonPassXpPerTier);
        public int XpIntoCurrentTier => Data.seasonXp % BalanceTables.SeasonPassXpPerTier;

        // Career-compatible surface (added in integration fix so DesiDrift.Career
        // callers keep working against this single canonical manager).
        public bool PremiumOwned => Data.premiumOwned;
        public int SeasonXp => Data.seasonXp;

        public float ProgressToNextTier
        {
            get
            {
                if (CurrentTier >= BalanceTables.SeasonPassTierCount) return 1f;
                return (float)XpIntoCurrentTier / BalanceTables.SeasonPassXpPerTier;
            }
        }

        public void AddSeasonXp(int amount) => AddSeasonXp(amount, "race");

        public void SetPremiumOwned(bool owned)
        {
            Data.premiumOwned = owned;
            Save();
        }

        public bool IsSeasonActive(DateTime utcNow)
        {
            if (!DateTime.TryParse(Data.seasonEndUtc, out var end)) return true;
            return utcNow.Date <= end.Date;
        }

        public TimeSpan TimeRemaining(DateTime utcNow)
        {
            if (!DateTime.TryParse(Data.seasonEndUtc, out var end)) return TimeSpan.Zero;
            return end - utcNow > TimeSpan.Zero ? end - utcNow : TimeSpan.Zero;
        }

        public bool IsFreeTierClaimed(int tier) => Data.claimedFreeTiers.Contains(tier);
        public bool IsPremiumTierClaimed(int tier) => Data.claimedPremiumTiers.Contains(tier);

        public void AddSeasonXp(int amount, string source)
        {
            if (amount <= 0 || !IsSeasonActive()) return;
            Data.seasonXp = Math.Min(Data.seasonXp + amount, BalanceTables.SeasonPassTierCount * BalanceTables.SeasonPassXpPerTier);
            Save();
        }

        public List<int> GetUnclaimedFreeTiers()
        {
            var result = new List<int>();
            for (int tier = 1; tier <= CurrentTier; tier++)
                if (!Data.claimedFreeTiers.Contains(tier)) result.Add(tier);
            return result;
        }

        public List<int> GetUnclaimedPremiumTiers()
        {
            var result = new List<int>();
            if (!Data.premiumOwned) return result;
            for (int tier = 1; tier <= CurrentTier; tier++)
                if (!Data.claimedPremiumTiers.Contains(tier)) result.Add(tier);
            return result;
        }

        private BalanceTables.SeasonPassTier TierData(int tier) => BalanceTables.SeasonPassTiers[tier - 1];

        private void GrantReward(string type, int amount, string carId)
        {
            var economy = Economy;
            if (economy == null) return;
            switch (type)
            {
                case "coins": economy.AddCoins(amount, "season_pass"); break;
                case "tokens": economy.AddTokens(amount, "season_pass"); break;
                case "blueprints":
                    if (!string.IsNullOrEmpty(carId)) ProgressionManager.Instance.AddBlueprints(carId, amount, "season_pass");
                    break;
                case "car":
                    if (!string.IsNullOrEmpty(carId)) economy.UnlockCar(carId);
                    break;
            }
        }

        public bool ClaimFreeReward(int tier)
        {
            if (tier < 1 || tier > BalanceTables.SeasonPassTierCount) return false;
            if (tier > CurrentTier) return false;
            if (Data.claimedFreeTiers.Contains(tier)) return false;
            var t = TierData(tier);
            GrantReward(t.FreeType, t.FreeAmount, t.FreeCarId);
            Data.claimedFreeTiers.Add(tier);
            Save();
            EventBus.Publish(new SeasonPassTierClaimedEvent(tier, false));
            return true;
        }

        public bool ClaimPremiumReward(int tier)
        {
            if (!Data.premiumOwned) return false;
            if (tier < 1 || tier > BalanceTables.SeasonPassTierCount) return false;
            if (tier > CurrentTier) return false;
            if (Data.claimedPremiumTiers.Contains(tier)) return false;
            var t = TierData(tier);
            GrantReward(t.PremiumType, t.PremiumAmount, t.PremiumCarId);
            Data.claimedPremiumTiers.Add(tier);
            Save();
            EventBus.Publish(new SeasonPassTierClaimedEvent(tier, true));
            return true;
        }

        public bool ClaimAllAvailable()
        {
            bool any = false;
            foreach (int tier in GetUnclaimedFreeTiers()) any |= ClaimFreeReward(tier);
            foreach (int tier in GetUnclaimedPremiumTiers()) any |= ClaimPremiumReward(tier);
            return any;
        }

        public Task<bool> BuyPremiumWithTokensAsync()
        {
            if (Data.premiumOwned) return Task.FromResult(false);
            var economy = Economy;
            if (economy == null) return Task.FromResult(false);
            if (!economy.SpendTokens(BalanceTables.SeasonPassPremiumTokenPrice, "season_pass_premium")) return Task.FromResult(false);
            Data.premiumOwned = true;
            Save();
            return Task.FromResult(true);
        }

        public async Task<bool> BuyPremiumWithIapAsync()
        {
            if (Data.premiumOwned) return false;
            if (!ServiceLocator.TryGet<IIAPService>(out var iap)) return false;
            bool ok = await iap.PurchaseAsync(BalanceTables.SeasonPassPremiumProductId);
            if (!ok) return false;
            Data.premiumOwned = true;
            Save();
            return true;
        }
    }
}
