using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Core;

namespace DesiDrift.VFX
{
    /// <summary>
    /// Central VFX spawner. Particle prefabs are pooled through PoolManager
    /// (keys registered in RegisterPools) so bursts never allocate at runtime.
    /// If PoolManager is absent (test scene), it falls back to Instantiate
    /// and destroys the instance after its lifetime.
    /// Nitro flames attach to the car exhaust and are started/stopped, not
    /// spawned per frame. Speed lines and camera shake are delegated to
    /// SpeedLinesEffect and CameraShake on the race camera.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        [Header("Particle Prefabs (pooled)")]
        [SerializeField] private GameObject petalBurstPrefab;
        [SerializeField] private GameObject tireSmokePrefab;
        [SerializeField] private GameObject sparkBurstPrefab;
        [SerializeField] private GameObject nitroFlamePrefab;
        [SerializeField] private GameObject crashDebrisPrefab;
        [SerializeField] private GameObject takedownExplosionPrefab;

        [Header("Pool Sizes")]
        [SerializeField] private int petalPoolSize = 6;
        [SerializeField] private int smokePoolSize = 12;
        [SerializeField] private int sparkPoolSize = 8;
        [SerializeField] private int flamePoolSize = 8;
        [SerializeField] private int debrisPoolSize = 6;
        [SerializeField] private int explosionPoolSize = 4;

        private const string PetalKey = "fx_petal";
        private const string SmokeKey = "fx_smoke";
        private const string SparkKey = "fx_spark";
        private const string FlameKey = "fx_flame";
        private const string DebrisKey = "fx_debris";
        private const string ExplosionKey = "fx_explosion";

        private readonly Dictionary<GameObject, string> _activeFlames = new Dictionary<GameObject, string>();
        private bool _poolsReady;

        private void Awake()
        {
            RegisterPools();
        }

        public void RegisterPools()
        {
            if (!PoolManager.Instance) return;
            RegisterPool(PetalKey, petalBurstPrefab, petalPoolSize);
            RegisterPool(SmokeKey, tireSmokePrefab, smokePoolSize);
            RegisterPool(SparkKey, sparkBurstPrefab, sparkPoolSize);
            RegisterPool(FlameKey, nitroFlamePrefab, flamePoolSize);
            RegisterPool(DebrisKey, crashDebrisPrefab, debrisPoolSize);
            RegisterPool(ExplosionKey, takedownExplosionPrefab, explosionPoolSize);
            _poolsReady = true;
        }

        private void RegisterPool(string key, GameObject prefab, int size)
        {
            if (prefab == null) return;
            PoolManager.Instance.CreatePool(key, prefab, size);
        }

        private GameObject Spawn(string key, GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
        {
            if (_poolsReady && prefab != null)
            {
                var obj = PoolManager.Instance.Get(key, position, rotation);
                var pooled = obj.GetComponent<PooledParticle>();
                if (pooled == null) pooled = obj.AddComponent<PooledParticle>();
                pooled.Begin(key, lifetime);
                return obj;
            }
            if (prefab == null) return null;
            var instance = Instantiate(prefab, position, rotation);
            Destroy(instance, lifetime);
            return instance;
        }

        public void SpawnPetalBurst(Vector3 position, int count = 24)
        {
            var obj = Spawn(PetalKey, petalBurstPrefab, position, Quaternion.identity, 2.5f);
            if (obj == null) return;
            var ps = obj.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var emission = ps.emission;
                emission.SetBurst(0, new ParticleSystem.Burst(0f, (short)count));
                ps.Play();
            }
        }

        public void SpawnTireSmoke(Vector3 position, Quaternion rotation)
        {
            Spawn(SmokeKey, tireSmokePrefab, position, rotation, 1.2f);
        }

        public void SpawnSparks(Vector3 position, Vector3 normal)
        {
            var obj = Spawn(SparkKey, sparkBurstPrefab, position, Quaternion.LookRotation(normal), 0.8f);
            if (obj == null) return;
            var ps = obj.GetComponent<ParticleSystem>();
            if (ps != null) ps.Play();
        }

        public void SpawnCrashDebris(Vector3 position)
        {
            Spawn(DebrisKey, crashDebrisPrefab, position, Quaternion.identity, 1.5f);
        }

        public void SpawnTakedownExplosion(Vector3 position)
        {
            Spawn(ExplosionKey, takedownExplosionPrefab, position, Quaternion.identity, 1.8f);
        }

        /// <summary>Attach a looping nitro flame to an exhaust transform. Returns the flame object.</summary>
        public GameObject StartNitroFlame(Transform exhaust, Color flameColour)
        {
            if (nitroFlamePrefab == null || exhaust == null) return null;
            var obj = _poolsReady
                ? PoolManager.Instance.Get(FlameKey, exhaust.position, exhaust.rotation, exhaust)
                : Instantiate(nitroFlamePrefab, exhaust);
            var ps = obj.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.startColor = flameColour;
                if (!ps.isPlaying) ps.Play();
            }
            _activeFlames[obj] = FlameKey;
            return obj;
        }

        public void StopNitroFlame(GameObject flame)
        {
            if (flame == null) return;
            var ps = flame.GetComponent<ParticleSystem>();
            if (ps != null) ps.Stop();
            if (_poolsReady && _activeFlames.TryGetValue(flame, out var key))
            {
                PoolManager.Instance.Release(key, flame);
                _activeFlames.Remove(flame);
            }
            else
            {
                Destroy(flame);
            }
        }

        public void StopAllFlames()
        {
            foreach (var flame in new List<GameObject>(_activeFlames.Keys)) StopNitroFlame(flame);
            _activeFlames.Clear();
        }
    }

    /// <summary>Attached at runtime to pooled particles so they return to the pool when done.</summary>
    public class PooledParticle : MonoBehaviour
    {
        private string _poolKey;
        private float _returnAt;
        private bool _active;

        public void Begin(string poolKey, float lifetime)
        {
            _poolKey = poolKey;
            _returnAt = Time.time + lifetime;
            _active = true;
        }

        private void Update()
        {
            if (!_active) return;
            if (Time.time >= _returnAt)
            {
                _active = false;
                if (PoolManager.Instance != null) PoolManager.Instance.Release(_poolKey, gameObject);
                else Destroy(gameObject);
            }
        }
    }
}
