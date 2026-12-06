using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using DesiDrift.Core;

namespace DesiDrift.World
{
    [Serializable]
    public class ValleyChunk
    {
        public string chunkId;
        public string displayName;
        public Vector3 centre;
        public float radius = 450f;
        public string addressableKey;
        public GameObject sceneRoot;
        [NonSerialized] public GameObject loadedRoot;
        [NonSerialized] public AsyncOperationHandle<GameObject> handle;
        [NonSerialized] public bool isLoaded;
        [NonSerialized] public bool isLoading;
    }

    public class ValleyWorldManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private float loadDistance = 520f;
        [SerializeField] private float unloadDistance = 680f;
        [SerializeField] private float checkIntervalSeconds = 0.5f;

        [Header("Chunks - 4 km2 valley, 3x3 grid")]
        [SerializeField] private List<ValleyChunk> chunks = new List<ValleyChunk>();

        [Header("Performance")]
        [SerializeField] private int maxConcurrentLoads = 2;

        public IReadOnlyList<ValleyChunk> Chunks => chunks;
        public event Action<ValleyChunk> OnChunkLoaded;
        public event Action<ValleyChunk> OnChunkUnloaded;

        private int _activeLoads;
        private Coroutine _loop;

        private void Awake()
        {
            if (chunks.Count == 0) BuildDefaultChunks();
            if (playerTransform == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }
        }

        private void OnEnable() => _loop = StartCoroutine(StreamingLoop());
        private void OnDisable() { if (_loop != null) StopCoroutine(_loop); }

        private void BuildDefaultChunks()
        {
            string[] names = { "BlossomAvenue", "TeaGardens", "PineForest", "HillVillage", "MonasteryHill", "WaterfallCliff", "PrayerBridge", "SnowPass", "Bazaar" };
            int i = 0;
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    chunks.Add(new ValleyChunk
                    {
                        chunkId = "chunk_" + names[i],
                        displayName = names[i],
                        centre = new Vector3(x * 650f, 0f, z * 650f),
                        radius = 480f,
                        addressableKey = "Valley/" + names[i]
                    });
                    i++;
                }
        }

        public void SetPlayer(Transform player) => playerTransform = player;

        private IEnumerator StreamingLoop()
        {
            var wait = new WaitForSeconds(checkIntervalSeconds);
            while (true)
            {
                if (playerTransform != null) UpdateStreaming();
                yield return wait;
            }
        }

        public void UpdateStreaming()
        {
            Vector3 p = playerTransform.position;
            foreach (var chunk in chunks)
            {
                float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(chunk.centre.x, 0f, chunk.centre.z));
                if (!chunk.isLoaded && !chunk.isLoading && d < loadDistance && _activeLoads < maxConcurrentLoads)
                    _ = LoadChunkAsync(chunk);
                else if (chunk.isLoaded && d > unloadDistance)
                    UnloadChunk(chunk);
            }
        }

        public async Task LoadChunkAsync(ValleyChunk chunk)
        {
            if (chunk.isLoaded || chunk.isLoading) return;
            chunk.isLoading = true;
            _activeLoads++;
            try
            {
                if (!string.IsNullOrEmpty(chunk.addressableKey))
                {
                    var handle = Addressables.LoadAssetAsync<GameObject>(chunk.addressableKey);
                    await handle.Task;
                    if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
                    {
                        chunk.handle = handle;
                        chunk.loadedRoot = Instantiate(handle.Result, chunk.centre, Quaternion.identity);
                        chunk.loadedRoot.name = "Loaded_" + chunk.chunkId;
                    }
                }
                if (chunk.loadedRoot == null && chunk.sceneRoot != null)
                {
                    chunk.sceneRoot.SetActive(true);
                    chunk.loadedRoot = chunk.sceneRoot;
                }
                chunk.isLoaded = chunk.loadedRoot != null;
                if (chunk.isLoaded) OnChunkLoaded?.Invoke(chunk);
            }
            catch (Exception e) { Debug.LogWarning($"[Valley] Chunk {chunk.chunkId} failed to load: {e.Message}"); }
            finally { chunk.isLoading = false; _activeLoads--; }
        }

        public void UnloadChunk(ValleyChunk chunk)
        {
            if (!chunk.isLoaded) return;
            if (chunk.loadedRoot != null && chunk.loadedRoot != chunk.sceneRoot) Destroy(chunk.loadedRoot);
            if (chunk.sceneRoot != null) chunk.sceneRoot.SetActive(false);
            if (chunk.handle.IsValid()) Addressables.Release(chunk.handle);
            chunk.loadedRoot = null;
            chunk.isLoaded = false;
            OnChunkUnloaded?.Invoke(chunk);
        }

        public ValleyChunk GetChunkAt(Vector3 worldPos)
        {
            ValleyChunk best = null;
            float bestD = float.MaxValue;
            foreach (var c in chunks)
            {
                float d = Vector3.Distance(worldPos, c.centre);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        public void UnloadAll()
        {
            foreach (var c in new List<ValleyChunk>(chunks)) UnloadChunk(c);
        }
    }
}
