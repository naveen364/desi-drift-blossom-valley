using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Cars
{
    /// <summary>
    /// Module 4: pure, testable upgrade maths. Each upgrade star adds a fixed
    /// percentage per level (see UpgradeData.statBoostPercent, default 5%).
    /// Levels are stored per stat in PlayerSaveData.CarProgress.
    /// </summary>
    public struct EffectiveCarStats
    {
        public int TopSpeedKmh;
        public float Acceleration;
        public float Handling;
        public float NitroPower;
        public float NitroCapacity;
        public int Stars;
        public float PowerRating;
    }

    public static class CarStatsCalculator
    {
        public const int MaxLevelPerStat = 5;
        public const float BoostPerLevelPercent = 5f;

        public static EffectiveCarStats Calculate(CarData car, CarProgress progress)
        {
            var result = new EffectiveCarStats
            {
                TopSpeedKmh = car.topSpeedKmh,
                Acceleration = car.acceleration,
                Handling = car.handling,
                NitroPower = car.nitroPower,
                NitroCapacity = car.nitroCapacity,
                Stars = progress != null ? progress.stars : 0
            };
            if (progress == null) { result.PowerRating = ComputePowerRating(result); return result; }

            result.TopSpeedKmh = (int)(car.topSpeedKmh * (1f + progress.topSpeedLevel * BoostPerLevelPercent / 100f));
            result.Acceleration = car.acceleration * (1f + progress.accelLevel * BoostPerLevelPercent / 100f);
            result.Handling = car.handling * (1f + progress.handlingLevel * BoostPerLevelPercent / 100f);
            result.NitroPower = car.nitroPower * (1f + progress.nitroLevel * BoostPerLevelPercent / 100f);
            result.NitroCapacity = car.nitroCapacity * (1f + progress.nitroLevel * BoostPerLevelPercent / 100f);
            result.PowerRating = ComputePowerRating(result);
            return result;
        }

        public static float ComputePowerRating(EffectiveCarStats stats)
        {
            return stats.TopSpeedKmh * 0.45f
                + stats.Acceleration * 22f
                + stats.Handling * 18f
                + stats.NitroPower * 15f;
        }

        public static int StarsFromLevels(CarProgress progress)
        {
            if (progress == null) return 0;
            int total = progress.topSpeedLevel + progress.accelLevel + progress.handlingLevel + progress.nitroLevel;
            return total / 4;
        }

        public static int UpgradeCostCoins(UpgradeData upgrade, int currentLevel)
        {
            if (upgrade == null) return 1000 * (currentLevel + 1);
            return upgrade.costCoins * (currentLevel + 1);
        }

        public static int UpgradeCostBlueprints(UpgradeData upgrade, int currentLevel)
        {
            if (upgrade == null) return 5 * (currentLevel + 1);
            return upgrade.costBlueprints * (currentLevel + 1);
        }

        public static bool IsMaxed(CarProgress progress, UpgradeStat stat)
        {
            if (progress == null) return false;
            return LevelOf(progress, stat) >= MaxLevelPerStat;
        }

        public static int LevelOf(CarProgress progress, UpgradeStat stat)
        {
            if (progress == null) return 0;
            switch (stat)
            {
                case UpgradeStat.TopSpeed: return progress.topSpeedLevel;
                case UpgradeStat.Acceleration: return progress.accelLevel;
                case UpgradeStat.Handling: return progress.handlingLevel;
                case UpgradeStat.Nitro: return progress.nitroLevel;
                default: return 0;
            }
        }

        public static void SetLevel(CarProgress progress, UpgradeStat stat, int level)
        {
            switch (stat)
            {
                case UpgradeStat.TopSpeed: progress.topSpeedLevel = level; break;
                case UpgradeStat.Acceleration: progress.accelLevel = level; break;
                case UpgradeStat.Handling: progress.handlingLevel = level; break;
                case UpgradeStat.Nitro: progress.nitroLevel = level; break;
            }
            progress.stars = StarsFromLevels(progress);
        }
    }
}
