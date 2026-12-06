using UnityEngine;

namespace DesiDrift.Data
{
    public enum CarClass { D, C, B, A, S }
    public enum RaceType { Circuit, Sprint, Elimination, TimeTrial, Takedown, Drift, CarHunt }

    [CreateAssetMenu(fileName = "NewCar", menuName = "Desi Drift/Car Data")]
    public class CarData : ScriptableObject
    {
        public string carId;
        public string displayName;
        public CarClass carClass;
        [TextArea] public string description;
        public int topSpeedKmh = 180;
        [Range(0f, 10f)] public float acceleration = 5f;
        [Range(0f, 10f)] public float handling = 5f;
        [Range(0f, 10f)] public float nitroPower = 5f;
        public float nitroCapacity = 100f;
        public int priceCoins;
        public int priceTokens;
        public int blueprintCost = 10;
        public int unlockLevel = 1;
        public GameObject carPrefab;
        public Sprite icon;
        public Sprite truckArtLivery;
        public Color bodyColor = Color.red;
        public int maxUpgradeStars = 5;
    }
}
