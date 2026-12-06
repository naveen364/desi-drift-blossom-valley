using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace DesiDrift.Services
{
    [Serializable]
    public class CarProgress
    {
        public string carId;
        public int stars;
        public int topSpeedLevel;
        public int accelLevel;
        public int handlingLevel;
        public int nitroLevel;
        public int paintIndex;
        public int wrapIndex;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int version = 1;
        public int coins = 5000;
        public int chaiTokens = 50;
        public int xp = 0;
        public int level = 1;
        public string selectedCarId = "hatch_desi_01";
        public string selectedCharacterId = "chai_chacha";
        public List<string> ownedCarIds = new List<string> { "hatch_desi_01" };
        public List<string> ownedCharacterIds = new List<string> { "chai_chacha" };
        public List<string> unlockedTrackIds = new List<string> { "blossom_avenue" };
        public List<CarProgress> carProgress = new List<CarProgress>();
        public List<string> completedEventIds = new List<string>();
        public Dictionary<string, int> eventStars = new Dictionary<string, int>();
        public int dailyLoginStreak = 1;
        public long lastLoginTicks;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.9f;
        public bool musicMuted;
        public bool sfxMuted;
        public int controlMode = 0;
        public int graphicsPreset = 1;
        public bool autoDriveAssist = true;
        public string language = "en";
    }

    public interface ICloudSaveProvider
    {
        Task<bool> UploadAsync(string json);
        Task<string> DownloadAsync();
    }

    public class LocalCloudSaveProvider : ICloudSaveProvider
    {
        public Task<bool> UploadAsync(string json) => Task.FromResult(true);
        public Task<string> DownloadAsync() => Task.FromResult<string>(null);
    }

    public interface ISaveService
    {
        PlayerSaveData Data { get; }
        Task InitializeAsync();
        Task SaveAsync();
        Task LoadAsync();
        Task<bool> TryCloudSyncAsync();
    }

    public class SaveService : ISaveService
    {
        public PlayerSaveData Data { get; private set; } = new PlayerSaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "save_v1.json");
        private string BackupPath => Path.Combine(Application.persistentDataPath, "save_v1.bak");
        private readonly ICloudSaveProvider _cloud = new LocalCloudSaveProvider();

        public async Task InitializeAsync()
        {
            await LoadAsync();
            Data.lastLoginTicks = DateTime.UtcNow.Ticks;
            await SaveAsync();
        }

        public Task LoadAsync()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<PlayerSaveData>(json);
                    if (loaded != null && loaded.version == 1) Data = loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Load failed, trying backup: {e.Message}");
                try
                {
                    if (File.Exists(BackupPath))
                    {
                        var json = File.ReadAllText(BackupPath);
                        var loaded = JsonUtility.FromJson<PlayerSaveData>(json);
                        if (loaded != null) Data = loaded;
                    }
                }
                catch (Exception e2) { Debug.LogError($"[Save] Backup load failed: {e2.Message}"); }
            }
            return Task.CompletedTask;
        }

        public Task SaveAsync()
        {
            try
            {
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                var json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e) { Debug.LogError($"[Save] Save failed: {e.Message}"); }
            return Task.CompletedTask;
        }

        public async Task<bool> TryCloudSyncAsync()
        {
            try
            {
                var json = JsonUtility.ToJson(Data);
                return await _cloud.UploadAsync(json);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] Cloud sync failed: {e.Message}"); return false; }
        }

        public void MarkDirty() { _ = SaveAsync(); }
    }
}
