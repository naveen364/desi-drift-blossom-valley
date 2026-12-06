using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using DesiDrift.Data;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: registry for the 8 characters, plus shard inventory and the
    /// secret-unlock counter for Sheru. Shards and race-win counts are kept in
    /// characters_v1.json next to the main save because PlayerSaveData has no
    /// per-character shard field. Owned characters stay in SaveService.
    /// </summary>
    [Serializable]
    public class ShardEntry
    {
        public string characterId;
        public int count;
    }

    [Serializable]
    public class CharacterProgressSave
    {
        public int version = 1;
        public List<ShardEntry> shards = new List<ShardEntry>();
        public int totalRaceWins;
    }

    [CreateAssetMenu(fileName = "CharacterDatabase", menuName = "Desi Drift/Character Database")]
    public class CharacterDatabase : ScriptableObject
    {
        [SerializeField] private List<CharacterData> characters = new List<CharacterData>();

        public IReadOnlyList<CharacterData> AllCharacters => characters;
        public int Count => characters.Count;

        private CharacterProgressSave _progress = new CharacterProgressSave();
        private string ProgressPath => Path.Combine(Application.persistentDataPath, "characters_v1.json");
        private bool _progressLoaded;

        private void OnEnable()
        {
            if (characters == null) characters = new List<CharacterData>();
            if (characters.Count == 0) PopulateFromCatalog();
        }

        public void PopulateFromCatalog()
        {
            characters.Clear();
            foreach (var def in CharacterCatalog.All)
            {
                var data = CreateInstance<CharacterData>();
                data.characterId = def.CharacterId;
                data.displayName = def.DisplayName;
                data.catchphrase = def.Catchphrase;
                data.passiveAbilityId = def.PassiveAbilityId;
                data.passiveDescription = def.PassiveDescription;
                data.bio = def.Bio;
                data.unlockCostCoins = def.UnlockCostCoins;
                data.shardCost = def.ShardCost;
                data.isSecretUnlock = def.IsSecretUnlock;
                data.name = def.CharacterId;
                characters.Add(data);
            }
        }

        public CharacterData GetById(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            return characters.FirstOrDefault(c => c != null && c.characterId == characterId);
        }

        public CharacterData GetStarter() => GetById("chai_chacha") ?? characters.FirstOrDefault();

        public List<CharacterData> GetUnlockable() => characters.Where(c => c != null && !c.isSecretUnlock).ToList();
        public List<CharacterData> GetSecret() => characters.Where(c => c != null && c.isSecretUnlock).ToList();

        // ---- Shards and secret unlock ----

        public void EnsureProgressLoaded()
        {
            if (_progressLoaded) return;
            _progressLoaded = true;
            try
            {
                if (File.Exists(ProgressPath))
                {
                    var loaded = JsonUtility.FromJson<CharacterProgressSave>(File.ReadAllText(ProgressPath));
                    if (loaded != null) _progress = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Characters] Progress load failed: {e.Message}"); }
        }

        private void SaveProgress()
        {
            try { File.WriteAllText(ProgressPath, JsonUtility.ToJson(_progress, true)); }
            catch (Exception e) { Debug.LogError($"[Characters] Progress save failed: {e.Message}"); }
        }

        public int GetShardCount(string characterId)
        {
            EnsureProgressLoaded();
            var entry = _progress.shards.Find(s => s.characterId == characterId);
            return entry != null ? entry.count : 0;
        }

        public void AddShards(string characterId, int count)
        {
            if (count <= 0 || string.IsNullOrEmpty(characterId)) return;
            EnsureProgressLoaded();
            var entry = _progress.shards.Find(s => s.characterId == characterId);
            if (entry == null)
            {
                entry = new ShardEntry { characterId = characterId, count = 0 };
                _progress.shards.Add(entry);
            }
            entry.count += count;
            SaveProgress();
        }

        public bool SpendShards(string characterId, int count)
        {
            EnsureProgressLoaded();
            var entry = _progress.shards.Find(s => s.characterId == characterId);
            if (entry == null || entry.count < count) return false;
            entry.count -= count;
            SaveProgress();
            return true;
        }

        public int TotalRaceWins
        {
            get { EnsureProgressLoaded(); return _progress.totalRaceWins; }
        }

        public void RecordRaceWin()
        {
            EnsureProgressLoaded();
            _progress.totalRaceWins++;
            SaveProgress();
        }

        /// <summary>Sheru's secret condition: 10 career/quick race wins.</summary>
        public bool IsSecretConditionMet(string characterId)
        {
            if (characterId != "sheru") return true;
            return TotalRaceWins >= 10;
        }
    }
}
