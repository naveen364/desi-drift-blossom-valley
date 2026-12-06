using UnityEngine;

namespace DesiDrift.Data
{
    [CreateAssetMenu(fileName = "NewTrack", menuName = "Desi Drift/Track Data")]
    public class TrackData : ScriptableObject
    {
        public string trackId;
        public string displayName;
        public string sceneName;
        public string addressableKey;
        public int lapCount = 2;
        public float lengthKm = 3.2f;
        public int difficulty = 1;
        public bool isNight;
        public int unlockLevel = 1;
        public Sprite minimapImage;
        public Sprite thumbnail;
        public int shortcutCount;
        public int nitroPadCount;
        public int rampCount;
    }
}
