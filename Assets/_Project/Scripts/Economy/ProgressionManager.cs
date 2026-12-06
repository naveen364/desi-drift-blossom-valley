using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Economy
{
    public readonly struct BlueprintChangedEvent { public readonly string CarId; public readonly int NewCount; public BlueprintChangedEvent(string id, int n) { CarId = id; NewCount = n; } }
    public readonly struct CarUpgradedEvent { public readonly string CarId; public readonly int NewStars; public CarUpgradedEvent(string id, int s) { CarId = id; NewStars = s; } }
    public readonly struct CarUnlockedByBlueprintsEvent { public readonly string CarId; public CarUnlockedByBlueprintsEvent(string id) { CarId = id; } }

    [Serializable]
    public class CarStarEntry { public string carId; public int stars; }
    [Serializable]
    public class BlueprintEntry { public string carId; public int count; }

    [Serializable]
    public class ProgressionSaveData
    {
        public int version = 1;
        public List<CarStarEntry> carStars = new List<CarStarEntry>();
        public List<BlueprintEntry> blueprints = new List<BlueprintEntry>();
        public int totalRacesWon;
        public int totalRacesPlayed;
        public int totalTakedowns;
        public int currentWinStreak;
        public int bestWinStreak;
    }

    /// <summary>
    /// Module 10 - player progression: level/XP (via EconomyService, whose
    /// curve is 100 * level and is mirrored in BalanceTables), car stars 1-5,
    /// blueprint collection per car, race stats and win streaks.
    /// New state lives in progression_v1.json so Module 1 SaveService is not
    /// edited. Coins / tokens / XP are always spent through EconomyService.
    /// </summary>
    public class ProgressionManager : MonoBehaviour
    {
        private static ProgressionManager _instance;
        public static ProgressionManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<ProgressionManager>();
                if (_instance == null)
                {
                    var go = new GameObject("ProgressionManager");
                    _instance = go.AddComponent<ProgressionManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ProgressionSaveData Data { get; private set; } = new ProgressionSaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "progression_v1.json");

        private IEconomyService Economy
        {
            get
            {
                if (ServiceLocator.TryGet<IEconomyService>(out var e)) return e;
                return null;
            }
        }

        private IAnalyticsService Analytics
        {
            get
            {
                if (ServiceLocator.TryGet<IAnalyticsService>(out var a)) return a;
                return null;
            }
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
                    var loaded = JsonUtility.FromJson<ProgressionSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Progression] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[Progression] Save failed: {e.Message}"); }
        }

        public int GetStars(string carId)
        {
            foreach (var e in Data.carStars)
                if (e.carId == carId) return e.stars;
            return 0;
        }

        public int GetBlueprints(string carId)
        {
            foreach (var e in Data.blueprints)
                if (e.carId == carId) return e.count;
            return 0;
        }

        public void AddBlueprints(string carId, int count, string source)
        {
            if (count <= 0 || string.IsNullOrEmpty(carId)) return;
            bool found = false;
            foreach (var e in Data.blueprints)
            {
                if (e.carId == carId) { e.count += count; found = true; break; }
            }
            if (!found) Data.blueprints.Add(new BlueprintEntry { carId = carId, count = count });
            Save();
            EventBus.Publish(new BlueprintChangedEvent(carId, GetBlueprints(carId)));
            Analytics?.LogEvent("blueprints_earned", new Dictionary<string, string> { { "car", carId }, { "count", count.ToString() }, { "source", source } });
        }

        public bool SpendBlueprints(string carId, int count)
        {
            if (GetBlueprints(carId) < count) return false;
            foreach (var e in Data.blueprints)
                if (e.carId == carId) { e.count -= count; break; }
            Save();
            EventBus.Publish(new BlueprintChangedEvent(carId, GetBlueprints(carId)));
            return true;
        }

        public bool CanUpgrade(string carId, string carClass, out string reason)
        {
            int current = GetStars(carId);
            if (current >= 5) { reason = "This car is already at max 5 stars."; return false; }
            int target = current + 1;
            // Stars 4-5 are blueprint-only by design (FairEconomyGuard caps token
            // shortcuts at star 3). There is no token-buy path here at all, so
            // the upgrade below is always paid in coins + earned blueprints.
            var cost = BalanceTables.GetUpgradeCost(carClass, target);
            if (GetBlueprints(carId) < cost.Blueprints)
            {
                reason = $"Need {cost.Blueprints} blueprints for {carId} (have {GetBlueprints(carId)}). Race to earn more.";
                return false;
            }
            var economy = Economy;
            if (economy == null) { reason = "Economy service is not ready yet."; return false; }
            if (economy.Coins < cost.Coins)
            {
                reason = $"Need {cost.Coins} coins for star {target} (have {economy.Coins}).";
                return false;
            }
            reason = "";
            return true;
        }

        public bool UpgradeCar(string carId, string carClass)
        {
            if (!CanUpgrade(carId, carClass, out string reason))
            {
                Debug.Log($"[Progression] Upgrade blocked: {reason}");
                return false;
            }
            int target = GetStars(carId) + 1;
            var cost = BalanceTables.GetUpgradeCost(carClass, target);
            var economy = Economy;
            if (economy == null) return false;
            if (!economy.SpendCoins(cost.Coins, $"upgrade_{carId}_star{target}")) return false;
            if (!SpendBlueprints(carId, cost.Blueprints))
            {
                economy.AddCoins(cost.Coins, "upgrade_refund");
                return false;
            }
            bool found = false;
            foreach (var e in Data.carStars)
            {
                if (e.carId == carId) { e.stars = target; found = true; break; }
            }
            if (!found) Data.carStars.Add(new CarStarEntry { carId = carId, stars = target });
            Save();
            EventBus.Publish(new CarUpgradedEvent(carId, target));
            Analytics?.LogEvent("car_upgraded", new Dictionary<string, string> { { "car", carId }, { "stars", target.ToString() } });
            return true;
        }

        public float GetStatBoostPercent(string carId) => BalanceTables.StarStatBoostPercent(GetStars(carId));

        public bool CanUnlockWithBlueprints(string carId, string carClass, out string reason)
        {
            var economy = Economy;
            if (economy != null && economy.OwnsCar(carId)) { reason = "You already own this car."; return false; }
            int need = BalanceTables.BlueprintsToUnlock(carClass);
            if (GetBlueprints(carId) < need)
            {
                reason = $"Need {need} blueprints to unlock {carId} (have {GetBlueprints(carId)}).";
                return false;
            }
            reason = "";
            return true;
        }

        public bool UnlockCarWithBlueprints(string carId, string carClass)
        {
            if (!CanUnlockWithBlueprints(carId, carClass, out string reason))
            {
                Debug.Log($"[Progression] Unlock blocked: {reason}");
                return false;
            }
            int need = BalanceTables.BlueprintsToUnlock(carClass);
            if (!SpendBlueprints(carId, need)) return false;
            var economy = Economy;
            if (economy == null) return false;
            if (!economy.UnlockCar(carId)) return false;
            EventBus.Publish(new CarUnlockedByBlueprintsEvent(carId));
            return true;
        }

        public int XpForLevel(int level) => BalanceTables.XpForLevel(level);

        public void AwardRaceResult(string trackId, string carId, int position, int starsEarned, int takedowns)
        {
            Data.totalRacesPlayed++;
            bool won = position == 1;
            if (won) { Data.totalRacesWon++; Data.currentWinStreak++; Data.bestWinStreak = Math.Max(Data.bestWinStreak, Data.currentWinStreak); }
            else Data.currentWinStreak = 0;
            Data.totalTakedowns += takedowns;

            var reward = BalanceTables.GetRaceReward(position);
            int coins = reward.Coins + starsEarned * BalanceTables.StarBonusCoins + takedowns * BalanceTables.TakedownBonusCoins;
            int xp = reward.Xp + starsEarned * BalanceTables.StarBonusXp + takedowns * BalanceTables.TakedownBonusXp;
            if (won && Data.currentWinStreak >= 2) coins += BalanceTables.WinStreakBonusCoins;

            var guard = FairEconomyGuard.Instance;
            if (guard.CanEarnRaceReward(out _))
            {
                guard.RecordRewardedRace();
            }
            else
            {
                coins = 0;
            }

            if (!guard.ValidateRaceReward(position, coins, xp, out string vReason))
            {
                Debug.LogWarning($"[Progression] Reward validation failed: {vReason}");
                coins = reward.Coins;
                xp = reward.Xp;
            }

            var economy = Economy;
            if (economy != null)
            {
                if (coins > 0) economy.AddCoins(coins, $"race_{trackId}_pos{position}");
                economy.AddXp(xp, $"race_{trackId}");
            }

            string bpCar = string.IsNullOrEmpty(carId) ? "hatch_desi_01" : carId;
            int bpDrop = position == 1 ? BalanceTables.BlueprintDropFirstPlace : position <= 3 ? BalanceTables.BlueprintDropTop3 : BalanceTables.BlueprintDropOther;
            AddBlueprints(bpCar, bpDrop, "race");

            Save();
            Analytics?.LogRaceEnd(trackId, position, starsEarned, coins);
        }
    }
}
