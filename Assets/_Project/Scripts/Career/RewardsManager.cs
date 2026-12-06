using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;
using BlueprintEntry = DesiDrift.Economy.BlueprintEntry;
using ShardEntry = DesiDrift.Characters.ShardEntry;

namespace DesiDrift.Career
{
    [Serializable]
    public struct Reward
    {
        public RewardType type;
        public string id;
        public int amount;
        public string label;
        public Reward(RewardType t, string i, int a, string l) { type = t; id = i; amount = a; label = l; }
    }

    public enum RewardType { Coins, ChaiTokens, Xp, Blueprint, CharacterShard, CarUnlock, SeasonPassXp }

    // INTEGRATION FIX: BlueprintEntry / ShardEntry are no longer defined here.
    // Canonical BlueprintEntry is DesiDrift.Economy.BlueprintEntry (ProgressionManager)
    // and canonical ShardEntry is DesiDrift.Characters.ShardEntry (CharacterDatabase);
    // both are brought in via the using aliases at the top of this file so the
    // RewardsSaveFile shape below is unchanged.

    [Serializable]
    public class RewardsSaveFile
    {
        public int version = 1;
        public List<BlueprintEntry> blueprints = new List<BlueprintEntry>();
        public List<ShardEntry> shards = new List<ShardEntry>();
        public List<string> claimedStarRewards = new List<string>();
        public List<string> claimedSeasonPassTiers = new List<string>();
        public long lastDailyLoginTicks;
        public int dailyLoginStreak;
    }

    /// <summary>
    /// All reward granting and claiming goes through here so coins, XP,
    /// blueprints and shards can never be granted twice for the same event.
    /// Blueprints/shards live in rewards_save.json because PlayerSaveData
    /// (Module 1) has no blueprint/shard fields.
    /// </summary>
    public class RewardsManager : MonoBehaviour
    {
        public static RewardsManager Instance { get; private set; }

        public event Action<List<Reward>> OnRewardsGranted;
        public event Action<List<Reward>> OnRewardsClaimed;

        private RewardsSaveFile _save = new RewardsSaveFile();
        private string SavePath => Path.Combine(Application.persistentDataPath, "rewards_save.json");
        private IEconomyService _economy;
        private ISaveService _saveService;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _economy);
            ServiceLocator.TryGet(out _saveService);
        }

        // ---------- Race rewards ----------
        public List<Reward> GrantRaceRewards(RaceEventData ev, int finishPosition, int stars, bool improvedStars)
        {
            var rewards = new List<Reward>();
            if (ev == null) return rewards;
            int coins = finishPosition <= 1 ? ev.rewardCoinsFirst : Mathf.Max(100, ev.rewardCoinsFirst / Math.Max(1, finishPosition));
            if (ev.isBossRace) coins *= 2;
            rewards.Add(new Reward(RewardType.Coins, "coins", coins, $"+{coins} Coins"));
            rewards.Add(new Reward(RewardType.Xp, "xp", ev.rewardXp, $"+{ev.rewardXp} XP"));
            if (improvedStars && stars >= 2 && !string.IsNullOrEmpty(ev.blueprintCarId))
            {
                int bp = ev.blueprintRewardCount;
                AddBlueprints(ev.blueprintCarId, bp);
                rewards.Add(new Reward(RewardType.Blueprint, ev.blueprintCarId, bp, $"+{bp} {ev.blueprintCarId} Blueprint"));
            }
            if (ev.isBossRace && stars >= 1)
            {
                AddShards("chai_chacha", 5);
                rewards.Add(new Reward(RewardType.CharacterShard, "chai_chacha", 5, "+5 Chai Chacha Shards"));
            }
            ApplyRewards(rewards);
            OnRewardsGranted?.Invoke(rewards);
            return rewards;
        }

        public List<Reward> GrantModeRewards(string modeId, int score, int position)
        {
            int coins = 200 + Mathf.Clamp(score / 100, 0, 800) + (position <= 1 ? 300 : 0);
            var rewards = new List<Reward>
            {
                new Reward(RewardType.Coins, "coins", coins, $"+{coins} Coins"),
                new Reward(RewardType.Xp, "xp", 80, "+80 XP")
            };
            ApplyRewards(rewards);
            OnRewardsGranted?.Invoke(rewards);
            return rewards;
        }

        // ---------- Star milestone rewards (claimed once per threshold) ----------
        public List<Reward> GetStarMilestoneRewards(int totalStars)
        {
            var milestones = new (int stars, Reward reward)[]
            {
                (12, new Reward(RewardType.ChaiTokens, "tokens", 20, "+20 Chai Tokens")),
                (24, new Reward(RewardType.Blueprint, "hatch_desi_01", 5, "+5 Blossom Hatch Blueprints")),
                (48, new Reward(RewardType.ChaiTokens, "tokens", 50, "+50 Chai Tokens")),
                (72, new Reward(RewardType.Blueprint, "rickshaw_racer_01", 5, "+5 Rickshaw Racer Blueprints")),
                (96, new Reward(RewardType.ChaiTokens, "tokens", 100, "+100 Chai Tokens")),
            };
            var claimable = new List<Reward>();
            foreach (var (stars, reward) in milestones)
            {
                string key = $"stars_{stars}";
                if (totalStars >= stars && !_save.claimedStarRewards.Contains(key)) claimable.Add(reward);
            }
            return claimable;
        }

        public List<Reward> ClaimStarMilestones(int totalStars)
        {
            var claimable = GetStarMilestoneRewards(totalStars);
            if (claimable.Count == 0) return claimable;
            var thresholds = new[] { 12, 24, 48, 72, 96 };
            foreach (var t in thresholds)
                if (totalStars >= t) _save.claimedStarRewards.Add($"stars_{t}");
            ApplyRewards(claimable);
            Save();
            OnRewardsClaimed?.Invoke(claimable);
            return claimable;
        }

        // ---------- Daily login ----------
        // INTEGRATION FIX: delegates to the single canonical daily-login owner,
        // DesiDrift.Economy.DailyLoginSystem (daily_login_v1.json, rewards from
        // BalanceTables). This method no longer grants its own separate rewards
        // or writes its own streak, so a day can never be claimed twice from
        // two different stores. _save.dailyLoginStreak / lastDailyLoginTicks
        // are kept only as a mirror for older saves.
        public List<Reward> ClaimDailyLogin()
        {
            var daily = DesiDrift.Economy.DailyLoginSystem.Instance;
            if (daily == null || !daily.CanClaimToday()) return new List<Reward>();
            if (!daily.ClaimDailyReward()) return new List<Reward>();
            var table = DesiDrift.Economy.BalanceTables.GetDailyLoginReward(daily.Data.streak);
            var rewards = new List<Reward>();
            if (table.Coins > 0) rewards.Add(new Reward(RewardType.Coins, "coins", table.Coins, $"+{table.Coins} Coins"));
            if (table.Tokens > 0) rewards.Add(new Reward(RewardType.ChaiTokens, "tokens", table.Tokens, $"+{table.Tokens} Chai Tokens"));
            if (table.Blueprints > 0 && !string.IsNullOrEmpty(table.BlueprintCarId))
                rewards.Add(new Reward(RewardType.Blueprint, table.BlueprintCarId, table.Blueprints, $"+{table.Blueprints} {table.BlueprintCarId} Blueprint"));
            _save.dailyLoginStreak = daily.Data.streak;
            _save.lastDailyLoginTicks = DateTime.UtcNow.Ticks;
            Save();
            OnRewardsClaimed?.Invoke(rewards);
            return rewards;
        }

        public int DailyLoginStreak
        {
            get
            {
                var daily = DesiDrift.Economy.DailyLoginSystem.Instance;
                return daily != null ? daily.Data.streak : _save.dailyLoginStreak;
            }
        }

        public bool DailyLoginAvailableToday
        {
            get
            {
                var daily = DesiDrift.Economy.DailyLoginSystem.Instance;
                if (daily != null) return daily.CanClaimToday();
                var today = DateTime.UtcNow.Date;
                var last = new DateTime(_save.lastDailyLoginTicks, DateTimeKind.Utc).Date;
                return last != today;
            }
        }

        // ---------- Blueprints / shards ----------
        public void AddBlueprints(string carId, int count)
        {
            if (string.IsNullOrEmpty(carId) || count <= 0) return;
            var e = _save.blueprints.FirstOrDefault(b => b.carId == carId);
            if (e == null) { e = new BlueprintEntry { carId = carId }; _save.blueprints.Add(e); }
            e.count += count;
            Save();
        }

        public int GetBlueprints(string carId) =>
            _save.blueprints.FirstOrDefault(b => b.carId == carId)?.count ?? 0;

        public bool SpendBlueprints(string carId, int count)
        {
            var e = _save.blueprints.FirstOrDefault(b => b.carId == carId);
            if (e == null || e.count < count) return false;
            e.count -= count;
            Save();
            return true;
        }

        public void AddShards(string characterId, int count)
        {
            if (string.IsNullOrEmpty(characterId) || count <= 0) return;
            var e = _save.shards.FirstOrDefault(s => s.characterId == characterId);
            if (e == null) { e = new ShardEntry { characterId = characterId }; _save.shards.Add(e); }
            e.count += count;
            Save();
        }

        public int GetShards(string characterId) =>
            _save.shards.FirstOrDefault(s => s.characterId == characterId)?.count ?? 0;

        public bool SpendShards(string characterId, int count)
        {
            var e = _save.shards.FirstOrDefault(s => s.characterId == characterId);
            if (e == null || e.count < count) return false;
            e.count -= count;
            Save();
            return true;
        }

        public bool TryUnlockCarWithBlueprints(CarData car)
        {
            if (car == null || _economy == null) return false;
            if (_economy.OwnsCar(car.carId)) return false;
            if (!SpendBlueprints(car.carId, car.blueprintCost)) return false;
            _economy.UnlockCar(car.carId);
            return true;
        }

        // ---------- Season pass ----------
        // INTEGRATION FIX: delegates to the single canonical owner,
        // DesiDrift.Economy.SeasonPassManager (season_pass_v1.json, rewards from
        // BalanceTables). The Economy manager already grants the reward, so this
        // method must NOT call ApplyRewards again. The Reward returned here only
        // describes what the Economy manager granted, for UI display.
        // _save.claimedSeasonPassTiers is kept only for older saves.
        public List<Reward> ClaimSeasonPassTier(SeasonPassTier tier, bool premiumOwned)
        {
            if (tier == null) return new List<Reward>();
            var pass = DesiDrift.Economy.SeasonPassManager.Instance;
            if (pass == null) return new List<Reward>();
            bool claimed = premiumOwned ? pass.ClaimPremiumReward(tier.tierNumber) : pass.ClaimFreeReward(tier.tierNumber);
            if (!claimed) return new List<Reward>();
            var table = DesiDrift.Economy.BalanceTables.SeasonPassTiers[tier.tierNumber - 1];
            string type = premiumOwned ? table.PremiumType : table.FreeType;
            int amount = premiumOwned ? table.PremiumAmount : table.FreeAmount;
            string carId = premiumOwned ? table.PremiumCarId : table.FreeCarId;
            var reward = new Reward(PassTypeToRewardType(type), string.IsNullOrEmpty(carId) ? type : carId, amount, $"+{amount} {type}");
            var list = new List<Reward> { reward };
            OnRewardsClaimed?.Invoke(list);
            return list;
        }

        private static RewardType PassTypeToRewardType(string type)
        {
            switch (type)
            {
                case "coins": return RewardType.Coins;
                case "tokens": return RewardType.ChaiTokens;
                case "blueprints": return RewardType.Blueprint;
                case "car": return RewardType.CarUnlock;
                default: return RewardType.Coins;
            }
        }

        public bool IsSeasonPassTierClaimed(int tierNumber, bool premium)
        {
            var pass = DesiDrift.Economy.SeasonPassManager.Instance;
            if (pass == null) return _save.claimedSeasonPassTiers.Contains($"pass_{tierNumber}_{(premium ? "premium" : "free")}");
            return premium ? pass.IsPremiumTierClaimed(tierNumber) : pass.IsFreeTierClaimed(tierNumber);
        }

        // ---------- Internals ----------
        private void ApplyRewards(List<Reward> rewards)
        {
            if (_economy == null) ServiceLocator.TryGet(out _economy);
            foreach (var r in rewards)
            {
                switch (r.type)
                {
                    case RewardType.Coins: _economy?.AddCoins(r.amount, "reward"); break;
                    case RewardType.ChaiTokens: _economy?.AddTokens(r.amount, "reward"); break;
                    case RewardType.Xp: _economy?.AddXp(r.amount, "reward"); break;
                    case RewardType.Blueprint: AddBlueprints(r.id, r.amount); break;
                    case RewardType.CharacterShard: AddShards(r.id, r.amount); break;
                    case RewardType.CarUnlock: _economy?.UnlockCar(r.id); break;
                }
            }
        }

        private void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<RewardsSaveFile>(File.ReadAllText(SavePath));
                    if (loaded != null) _save = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Rewards] Load failed: {e.Message}"); }
        }

        private void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogError($"[Rewards] Save failed: {e.Message}"); }
        }
    }
}
