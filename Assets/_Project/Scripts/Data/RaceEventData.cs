using UnityEngine;

namespace DesiDrift.Data
{
    [CreateAssetMenu(fileName = "NewEvent", menuName = "Desi Drift/Race Event Data")]
    public class RaceEventData : ScriptableObject
    {
        public string eventId;
        public string displayName;
        public int season = 1;
        public int orderInSeason = 1;
        public TrackData track;
        public RaceType raceType = RaceType.Circuit;
        public CarClass requiredClass = CarClass.D;
        public CarClass maxClass = CarClass.S;
        public int opponentCount = 7;
        public int entryCostCoins;
        public int rewardCoinsFirst = 500;
        public int rewardXp = 100;
        public int blueprintRewardCount = 2;
        public string blueprintCarId;
        public bool isBossRace;
        public int recommendedPower = 100;
    }
}
