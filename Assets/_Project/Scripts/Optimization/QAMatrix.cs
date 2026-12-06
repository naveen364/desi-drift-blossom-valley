using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DesiDrift.Optimization
{
    /// <summary>
    /// QA test matrix data. The same device list is written to qa_matrix.csv
    /// at the project root. Add a row per device you actually test on; the
    /// matrix covers the spread the game must support: 4 GB / 6 GB / 8 GB,
    /// Snapdragon 7-series and 8-series, Android 11-15, phone and tablet
    /// screen sizes, 60 FPS and 30 FPS modes.
    /// </summary>
    [System.Serializable]
    public class DeviceTestEntry
    {
        public string deviceName;
        public string chipset;
        public int ramGb;
        public string androidVersion;
        public string screenSize;
        public string screenResolution;
        public string expectedPreset;
        public int targetFps;
        public bool tested;
        public string result;
        public string notes;

        public DeviceTestEntry(string device, string chipset, int ram, string android, string size, string resolution, string preset, int fps)
        {
            deviceName = device;
            this.chipset = chipset;
            ramGb = ram;
            androidVersion = android;
            screenSize = size;
            screenResolution = resolution;
            expectedPreset = preset;
            targetFps = fps;
            tested = false;
            result = "Not tested";
            notes = string.Empty;
        }
    }

    public static class QAMatrix
    {
        public static List<DeviceTestEntry> GetDefaultMatrix()
        {
            return new List<DeviceTestEntry>
            {
                new DeviceTestEntry("iQOO 15R", "Snapdragon 8 Gen 5", 12, "Android 15", "6.59 in", "1260x2800", "High", 60),
                new DeviceTestEntry("Samsung Galaxy A55", "Exynos 1480", 8, "Android 14", "6.6 in", "1080x2340", "High", 60),
                new DeviceTestEntry("OnePlus Nord CE 4", "Snapdragon 7 Gen 3", 8, "Android 14", "6.7 in", "1080x2412", "Medium", 60),
                new DeviceTestEntry("Redmi Note 13 Pro", "Snapdragon 7s Gen 2", 8, "Android 13", "6.67 in", "1220x2712", "Medium", 60),
                new DeviceTestEntry("Realme 12 Pro", "Snapdragon 6 Gen 1", 6, "Android 14", "6.7 in", "1080x2412", "Medium", 60),
                new DeviceTestEntry("Samsung Galaxy M34", "Exynos 1280", 6, "Android 13", "6.5 in", "1080x2340", "Medium", 60),
                new DeviceTestEntry("Moto G84", "Snapdragon 695", 8, "Android 13", "6.5 in", "1080x2400", "Medium", 60),
                new DeviceTestEntry("Poco X6", "Snapdragon 7s Gen 2", 8, "Android 13", "6.67 in", "1220x2712", "Medium", 60),
                new DeviceTestEntry("Redmi Note 12", "Snapdragon 685", 4, "Android 13", "6.67 in", "1080x2400", "Low", 30),
                new DeviceTestEntry("Samsung Galaxy A14", "Exynos 1330", 4, "Android 13", "6.6 in", "1080x2408", "Low", 30),
                new DeviceTestEntry("Realme Narzo 60", "Dimensity 6020", 4, "Android 13", "6.43 in", "1080x2400", "Low", 30),
                new DeviceTestEntry("Pixel 7a", "Tensor G2", 8, "Android 14", "6.1 in", "1080x2400", "Medium", 60),
                new DeviceTestEntry("OnePlus Pad Go (tablet)", "Helio G99", 8, "Android 13", "11.35 in", "1720x2408", "Medium", 60),
                new DeviceTestEntry("Samsung Galaxy Tab A9", "Helio G99", 4, "Android 13", "8.7 in", "800x1340", "Low", 30),
            };
        }

        public static readonly string[] TestAreas =
        {
            "Boot to Main Menu under 5s on Low, under 3s on High",
            "Race 60 FPS (Medium/High) / 30 FPS (Low) sustained 60s, no drops below target minus 5",
            "Nitro, drift, takedown, airborne stunts all trigger audio + VFX",
            "Adaptive music crossfades hub to race without a cut",
            "Post-process presets: Day, Golden Hour, Night Neon, Rain all render correctly",
            "Petal particles visible in hub, density scales down on Low",
            "Memory within budget after 3 consecutive races (see MemoryBudget)",
            "No crash after 10 races, background/foreground, low-memory event",
            "AAB under 150 MB base; PAD packs download on demand",
            "Safe area: HUD not clipped on notch / punch-hole phones",
            "Hindi + English UI strings present on all screens",
            "Offline play: career races work with no network",
        };

        public static string ToCsv(List<DeviceTestEntry> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Device,Chipset,RAM (GB),Android,Screen Size,Resolution,Expected Preset,Target FPS,Tested,Result,Notes");
            foreach (var e in entries)
            {
                sb.AppendLine($"\"{e.deviceName}\",\"{e.chipset}\",{e.ramGb},\"{e.androidVersion}\",\"{e.screenSize}\",\"{e.screenResolution}\",\"{e.expectedPreset}\",{e.targetFps},{(e.tested ? "Yes" : "No")},\"{e.result}\",\"{e.notes}\"");
            }
            return sb.ToString();
        }
    }
}
