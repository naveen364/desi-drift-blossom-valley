using UnityEngine;

namespace DesiDrift.Data
{
    public enum UpgradeStat { TopSpeed, Acceleration, Handling, Nitro }

    [CreateAssetMenu(fileName = "NewUpgrade", menuName = "Desi Drift/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        public string upgradeId;
        public string displayName;
        public UpgradeStat stat;
        public int starLevel = 1;
        public int costCoins = 1000;
        public int costBlueprints = 5;
        public float statBoostPercent = 5f;
        public string requiredCarId;
    }
}
