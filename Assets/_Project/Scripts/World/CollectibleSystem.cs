using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.World
{
    public enum CollectibleKind { Petal, ChaiCup }

    [Serializable]
    public class CollectibleSave
    {
        public List<string> collectedIds = new List<string>();
        public int totalPetals;
        public int totalChaiCups;
    }

    [Serializable]
    public class CollectibleDef
    {
        public string id;
        public CollectibleKind kind;
        public Vector3 position;
        public int coinValue = 25;
        public GameObject visualRoot;
        [NonSerialized] public bool collected;
    }

    public class CollectibleSystem : MonoBehaviour
    {
        [SerializeField] private List<CollectibleDef> collectibles = new List<CollectibleDef>();
        [SerializeField] private GameObject petalPrefab;
        [SerializeField] private GameObject chaiCupPrefab;
        [SerializeField] private float pickupRadius = 3.5f;
        [SerializeField] private AudioClip pickupClip;

        public IReadOnlyList<CollectibleDef> All => collectibles;
        public int CollectedPetals { get; private set; }
        public int CollectedChaiCups { get; private set; }
        public int TotalPetals { get; private set; }
        public int TotalChaiCups { get; private set; }
        public event Action<CollectibleDef> OnCollected;

        private CollectibleSave _save = new CollectibleSave();
        private Transform _player;
        private string SavePath => Path.Combine(Application.persistentDataPath, "collectibles.json");

        private void Awake()
        {
            LoadSave();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _player = player.transform;
        }

        private void Start()
        {
            if (collectibles.Count == 0) BuildDefaultCollectibles();
            foreach (var c in collectibles)
            {
                if (_save.collectedIds.Contains(c.id)) { c.collected = true; if (c.visualRoot != null) c.visualRoot.SetActive(false); }
            }
            TotalPetals = 0; TotalChaiCups = 0;
            foreach (var c in collectibles) { if (c.kind == CollectibleKind.Petal) TotalPetals++; else TotalChaiCups++; }
            CollectedPetals = _save.totalPetals;
            CollectedChaiCups = _save.totalChaiCups;
        }

        private void BuildDefaultCollectibles()
        {
            for (int i = 0; i < 40; i++)
                AddCollectible($"petal_{i:D2}", CollectibleKind.Petal, new Vector3(-800f + i * 42f, 2f, -300f + Mathf.Sin(i * 0.7f) * 120f), 25);
            for (int i = 0; i < 24; i++)
                AddCollectible($"chai_{i:D2}", CollectibleKind.ChaiCup, new Vector3(-600f + (i % 6) * 220f, 2f, -600f + (i / 6) * 300f), 50);
        }

        public CollectibleDef AddCollectible(string id, CollectibleKind kind, Vector3 pos, int coinValue)
        {
            var prefab = kind == CollectibleKind.Petal ? petalPrefab : chaiCupPrefab;
            GameObject root = prefab != null ? Instantiate(prefab, pos, Quaternion.identity, transform) : CreateFallbackVisual(kind, pos);
            root.name = id;
            var def = new CollectibleDef { id = id, kind = kind, position = pos, coinValue = coinValue, visualRoot = root };
            collectibles.Add(def);
            return def;
        }

        private GameObject CreateFallbackVisual(CollectibleKind kind, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(kind == CollectibleKind.Petal ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
            go.transform.position = pos;
            go.transform.localScale = kind == CollectibleKind.Petal ? Vector3.one * 0.5f : new Vector3(0.6f, 0.8f, 0.6f);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.material.color = kind == CollectibleKind.Petal ? new Color(1f, 0.65f, 0.78f) : new Color(0.85f, 0.55f, 0.25f);
            return go;
        }

        private void Update()
        {
            if (_player == null) return;
            foreach (var c in collectibles)
            {
                if (c.collected) continue;
                if (Vector3.Distance(_player.position, c.position) < pickupRadius) Collect(c);
                else if (c.visualRoot != null) c.visualRoot.transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            }
        }

        public bool Collect(CollectibleDef def)
        {
            if (def == null || def.collected) return false;
            def.collected = true;
            if (def.visualRoot != null) def.visualRoot.SetActive(false);
            _save.collectedIds.Add(def.id);
            if (def.kind == CollectibleKind.Petal) { CollectedPetals++; _save.totalPetals++; }
            else { CollectedChaiCups++; _save.totalChaiCups++; }
            Save();
            if (ServiceLocator.TryGet<IEconomyService>(out var economy)) economy.AddCoins(def.coinValue, "collectible_" + def.id);
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && pickupClip != null) audio.PlaySFX(pickupClip, 0.8f);
            OnCollected?.Invoke(def);
            Debug.Log($"[Collectible] {def.id} collected (+{def.coinValue} coins)");
            return true;
        }

        public bool IsCollected(string id) => _save.collectedIds.Contains(id);
        public void SetPlayer(Transform player) => _player = player;

        private void LoadSave()
        {
            try { if (File.Exists(SavePath)) _save = JsonUtility.FromJson<CollectibleSave>(File.ReadAllText(SavePath)) ?? new CollectibleSave(); }
            catch (Exception e) { Debug.LogWarning($"[Collectible] Load failed: {e.Message}"); _save = new CollectibleSave(); }
        }

        private void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"[Collectible] Save failed: {e.Message}"); }
        }
    }
}
