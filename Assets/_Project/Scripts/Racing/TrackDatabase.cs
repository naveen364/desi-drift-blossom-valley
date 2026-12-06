using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Data;

namespace DesiDrift.Racing
{
    [System.Serializable]
    public class TrackInfo
    {
        public string trackId;
        public string displayName;
        public string sceneName;
        public string addressableKey;
        public int lapCount;
        public float lengthKm;
        public int difficulty;
        public bool isNight;
        public bool isClosedLoop;
        public int unlockLevel;
        public int shortcutCount;
        public int nitroPadCount;
        public int rampCount;
        public int checkpointCount;
        public float trackWidth;
        public float averageSpeedKmh;
        public string description;

        public float EstimatedLapSeconds => lengthKm > 0f && averageSpeedKmh > 1f ? lengthKm * 1000f / (averageSpeedKmh / 3.6f) : 150f;
        public TrackData ToTrackData()
        {
            var data = ScriptableObject.CreateInstance<TrackData>();
            data.trackId = trackId; data.displayName = displayName; data.sceneName = sceneName;
            data.addressableKey = addressableKey; data.lapCount = lapCount; data.lengthKm = lengthKm;
            data.difficulty = difficulty; data.isNight = isNight; data.unlockLevel = unlockLevel;
            data.shortcutCount = shortcutCount; data.nitroPadCount = nitroPadCount; data.rampCount = rampCount;
            return data;
        }
    }

    public static class TrackDatabase
    {
        public static readonly List<TrackInfo> AllTracks = new List<TrackInfo>
        {
            new TrackInfo { trackId = "blossom_avenue", displayName = "Blossom Avenue Sprint", sceneName = "Race", addressableKey = "Tracks/BlossomAvenue", lapCount = 1, lengthKm = 4.1f, difficulty = 1, isNight = false, isClosedLoop = false, unlockLevel = 1, shortcutCount = 1, nitroPadCount = 6, rampCount = 2, checkpointCount = 12, trackWidth = 14f, averageSpeedKmh = 165f, description = "Point-to-point sprint down the pink cherry-blossom avenue. Fast, wide, forgiving - the first race every player learns on." },
            new TrackInfo { trackId = "hairpin_heaven", displayName = "Hairpin Heaven", sceneName = "Race", addressableKey = "Tracks/HairpinHeaven", lapCount = 2, lengthKm = 3.4f, difficulty = 3, isNight = false, isClosedLoop = true, unlockLevel = 3, shortcutCount = 2, nitroPadCount = 5, rampCount = 1, checkpointCount = 14, trackWidth = 12f, averageSpeedKmh = 118f, description = "Tight mountain hairpins above the valley. Brake late, drift early, and do not touch the guardrail on the cliff side." },
            new TrackInfo { trackId = "monastery_loop", displayName = "Monastery Loop", sceneName = "Race", addressableKey = "Tracks/MonasteryLoop", lapCount = 2, lengthKm = 3.8f, difficulty = 2, isNight = false, isClosedLoop = true, unlockLevel = 2, shortcutCount = 1, nitroPadCount = 6, rampCount = 2, checkpointCount = 12, trackWidth = 13f, averageSpeedKmh = 142f, description = "A loop past the monastery, prayer-flag bridge and temple bells. Medium corners, one long straight for Perfect Burn." },
            new TrackInfo { trackId = "cliffside_waterfall", displayName = "Cliffside Waterfall", sceneName = "Race", addressableKey = "Tracks/CliffsideWaterfall", lapCount = 2, lengthKm = 4.4f, difficulty = 4, isNight = false, isClosedLoop = true, unlockLevel = 5, shortcutCount = 2, nitroPadCount = 7, rampCount = 3, checkpointCount = 14, trackWidth = 11f, averageSpeedKmh = 135f, description = "Narrow cliff road beside the waterfall. Mist, spray and a stone arch bridge. One mistake costs the race." },
            new TrackInfo { trackId = "tea_garden_circuit", displayName = "Tea Garden Circuit", sceneName = "Race", addressableKey = "Tracks/TeaGardenCircuit", lapCount = 3, lengthKm = 2.9f, difficulty = 2, isNight = false, isClosedLoop = true, unlockLevel = 4, shortcutCount = 1, nitroPadCount = 5, rampCount = 1, checkpointCount = 10, trackWidth = 15f, averageSpeedKmh = 148f, description = "Flowing circuit through terraced tea gardens. Wide and fast, built for takedowns and slipstream battles." },
            new TrackInfo { trackId = "neon_bazaar_night", displayName = "Neon Bazaar Night", sceneName = "Race", addressableKey = "Tracks/NeonBazaarNight", lapCount = 2, lengthKm = 3.6f, difficulty = 3, isNight = true, isClosedLoop = true, unlockLevel = 6, shortcutCount = 2, nitroPadCount = 8, rampCount = 2, checkpointCount = 12, trackWidth = 12f, averageSpeedKmh = 138f, description = "Night race through the neon-lit hill bazaar. Chai stalls, fairy lights and tight market corners under golden-hour street lamps." }
        };

        public static TrackInfo GetById(string trackId)
        {
            foreach (var t in AllTracks) if (t.trackId == trackId) return t;
            return AllTracks[0];
        }

        public static List<TrackInfo> GetUnlocked(int playerLevel)
        {
            var list = new List<TrackInfo>();
            foreach (var t in AllTracks) if (t.unlockLevel <= playerLevel) list.Add(t);
            return list;
        }
    }
}
