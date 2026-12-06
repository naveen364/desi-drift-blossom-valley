using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Data;

namespace DesiDrift.Career
{
    /// <summary>
    /// Authoring asset for one career season. Create via
    /// Assets > Create > Desi Drift > Career Season, assign its 6-10
    /// RaceEventData assets in order, then assign the season assets to
    /// CareerManager. If no season assets are assigned, CareerManager
    /// uses its built-in 4-season table instead.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCareerSeason", menuName = "Desi Drift/Career Season")]
    public class CareerSeasonData : ScriptableObject
    {
        public int seasonNumber = 1;
        public string displayName = "Blossom Beginnings";
        public string displayNameHi = "Blossom Shuruaat";
        public CarClass requiredCarClass = CarClass.D;
        public int starsToUnlock;
        [TextArea] public string description;
        public Sprite bannerImage;
        public List<RaceEventData> events = new List<RaceEventData>();
    }
}
