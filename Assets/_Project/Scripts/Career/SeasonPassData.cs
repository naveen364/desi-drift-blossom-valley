using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Career
{
    /// <summary>
    /// Season Pass: 30 tiers, free track for everyone, premium track for
    /// owners of the premium pass (IAP product "season_pass_premium").
    /// Progress is XP earned from any race or mode. This is data + claim
    /// logic only; the store purchase itself lives in IAPService (Module 1).
    /// </summary>
    // NOTE (integration fix): this is the ScriptableObject authoring shape for
    // SeasonPassData tiers only. The runtime tier table is the struct
    // DesiDrift.Economy.BalanceTables.SeasonPassTier, which is what the
    // canonical Economy SeasonPassManager grants from. Do not add a second
    // runtime claim path based on this class.
    [Serializable]
    public class SeasonPassTier
    {
        public int tierNumber;
        public int xpRequired = 200;
        public Reward freeReward;
        public Reward premiumReward;
    }

    [CreateAssetMenu(fileName = "NewSeasonPass", menuName = "Desi Drift/Season Pass")]
    public class SeasonPassData : ScriptableObject
    {
        public string seasonId = "season_1_blossom";
        public string displayName = "Blossom Season Pass";
        public DateTime seasonStartUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        public DateTime seasonEndUtc = new DateTime(2027, 1, 31, 23, 59, 59, DateTimeKind.Utc);
        public string premiumProductId = "season_pass_premium";
        public int premiumPriceTokens = 499;
        public List<SeasonPassTier> tiers = new List<SeasonPassTier>();

        public static SeasonPassData CreateDefault()
        {
            var data = CreateInstance<SeasonPassData>();
            for (int i = 1; i <= 30; i++)
            {
                var tier = new SeasonPassTier { tierNumber = i, xpRequired = 200 };
                tier.freeReward = i % 5 == 0
                    ? new Reward(RewardType.ChaiTokens, "tokens", 10, "+10 Chai Tokens")
                    : new Reward(RewardType.Coins, "coins", 300 + i * 20, $"+{300 + i * 20} Coins");
                tier.premiumReward = i == 30
                    ? new Reward(RewardType.CarUnlock, "hyper_blossom_01", 1, "Hyper Blossom (S Class)")
                    : i % 3 == 0
                        ? new Reward(RewardType.Blueprint, "hyper_blossom_01", 3, "+3 Hyper Blossom Blueprints")
                        : new Reward(RewardType.ChaiTokens, "tokens", 25, "+25 Chai Tokens");
                data.tiers.Add(tier);
            }
            return data;
        }
    }

    /// <summary>
    /// INTEGRATION FIX: thin delegating wrapper. The single canonical season-pass
    /// owner is DesiDrift.Economy.SeasonPassManager (season_pass_v1.json,
    /// 30 tiers, 100 XP per tier from BalanceTables). This Career wrapper keeps
    /// the old public API so HomeScreen / GameModeManager keep compiling, but
    /// it stores no state of its own: every XP / premium / tier read or write
    /// forwards to the Economy manager. Do not add a second SeasonPassManager
    /// to a scene and do not reintroduce PlayerPrefs season-pass storage.
    /// SeasonPassData / SeasonPassTier below remain as authoring data for the
    /// ScriptableObject asset only; runtime tier rewards come from BalanceTables.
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

        [SerializeField] private SeasonPassData seasonPass;
        public SeasonPassData Data => seasonPass;

        private DesiDrift.Economy.SeasonPassManager EconomyManager =>
            DesiDrift.Economy.SeasonPassManager.Instance;

        public bool PremiumOwned => EconomyManager != null && EconomyManager.PremiumOwned;
        public int SeasonXp => EconomyManager != null ? EconomyManager.SeasonXp : 0;
        public int CurrentTier => EconomyManager != null ? EconomyManager.CurrentTier : 0;
        public float ProgressToNextTier => EconomyManager != null ? EconomyManager.ProgressToNextTier : 0f;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            if (seasonPass == null) seasonPass = SeasonPassData.CreateDefault();
        }

        public void AddSeasonXp(int amount)
        {
            if (amount <= 0) return;
            EconomyManager?.AddSeasonXp(amount);
        }

        public void SetPremiumOwned(bool owned) => EconomyManager?.SetPremiumOwned(owned);

        public bool IsSeasonActive(DateTime utcNow) =>
            EconomyManager != null ? EconomyManager.IsSeasonActive(utcNow) : utcNow >= seasonPass.seasonStartUtc && utcNow <= seasonPass.seasonEndUtc;

        public TimeSpan TimeRemaining(DateTime utcNow) =>
            EconomyManager != null ? EconomyManager.TimeRemaining(utcNow) : (seasonPass.seasonEndUtc - utcNow > TimeSpan.Zero ? seasonPass.seasonEndUtc - utcNow : TimeSpan.Zero);
    }
}
