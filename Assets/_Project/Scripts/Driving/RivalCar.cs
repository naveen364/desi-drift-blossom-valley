using System.Collections;
using UnityEngine;

namespace DesiDrift.Driving
{
    public interface ITakedownTarget
    {
        string DisplayName { get; }
        bool IsWrecked { get; }
        float SpeedKmh { get; }
        void Wreck(float wreckDurationSeconds);
        void ApplyShockwave(Vector3 direction, float force);
        void ApplySlow(float factor, float durationSeconds);
    }

    [RequireComponent(typeof(Rigidbody))]
    public class RivalCar : MonoBehaviour, ITakedownTarget
    {
        public string DisplayName { get => displayName; set => displayName = value; }
        public string displayName = "Rival";
        public bool IsWrecked { get; private set; }
        public float SpeedKmh { get; private set; } = 120f;

        [Header("Wreck FX")]
        public GameObject wreckSmokePrefab;
        public float wreckDuration = 3.5f;
        public float respawnDistanceBehindPlayer = 60f;

        private Rigidbody _rb;
        private Collider[] _colliders;
        private float _baseSpeedKmh;
        private Coroutine _wreckRoutine;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
            _baseSpeedKmh = SpeedKmh;
        }

        public void SetSpeedKmh(float kmh) { SpeedKmh = kmh; _baseSpeedKmh = kmh; }

        public void Wreck(float wreckDurationSeconds)
        {
            if (IsWrecked) return;
            IsWrecked = true;
            if (_wreckRoutine != null) StopCoroutine(_wreckRoutine);
            _wreckRoutine = StartCoroutine(WreckRoutine(wreckDurationSeconds));
        }

        private IEnumerator WreckRoutine(float durationSeconds)
        {
            if (_rb != null)
            {
                _rb.AddForce(transform.up * 6f + transform.right * Random.Range(-3f, 3f), ForceMode.Impulse);
                _rb.AddTorque(transform.up * Random.Range(-4f, 4f), ForceMode.Impulse);
            }
            if (wreckSmokePrefab != null) Instantiate(wreckSmokePrefab, transform.position + Vector3.up, Quaternion.identity);
            SpeedKmh = 0f;
            yield return new WaitForSeconds(durationSeconds);
            IsWrecked = false;
            SpeedKmh = _baseSpeedKmh * 0.85f;
            if (_rb != null) { _rb.velocity = transform.forward * (SpeedKmh / 3.6f); _rb.angularVelocity = Vector3.zero; }
        }

        public void ApplyShockwave(Vector3 direction, float force)
        {
            if (IsWrecked) return;
            if (_rb != null) _rb.AddForce(direction.normalized * force, ForceMode.Impulse);
            StartCoroutine(SlowRoutine(0.55f, 1.2f));
        }

        public void ApplySlow(float factor, float durationSeconds)
        {
            if (IsWrecked) return;
            StartCoroutine(SlowRoutine(factor, durationSeconds));
        }

        private IEnumerator SlowRoutine(float factor, float durationSeconds)
        {
            float saved = SpeedKmh;
            SpeedKmh = saved * factor;
            yield return new WaitForSeconds(durationSeconds);
            if (!IsWrecked) SpeedKmh = saved;
        }

        public void RespawnBehind(Vector3 playerPosition, Quaternion playerRotation)
        {
            transform.SetPositionAndRotation(playerPosition - playerRotation * Vector3.forward * respawnDistanceBehindPlayer, playerRotation);
            if (_rb != null) { _rb.velocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; }
            IsWrecked = false;
            SpeedKmh = _baseSpeedKmh;
        }
    }
}
