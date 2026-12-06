using System.Collections;
using UnityEngine;
using DesiDrift.Core;

namespace DesiDrift.Nitro
{
    public class DhamakaBurst : MonoBehaviour
    {
        [Header("Wiring")]
        public NitroSystem nitro;
        public Driving.ArcadeCarController car;
        public Driving.CarCamera raceCamera;

        [Header("Tuning")]
        public float boostMultiplier = 2.1f;
        public float burstDurationSeconds = 3f;
        public float shockwaveRadius = 18f;
        public float shockwaveForce = 900f;
        public float cooldownSeconds = 8f;
        public GameObject shockwavePrefab;
        public AudioClip dhamakaSound;

        public bool IsActive { get; private set; }
        public bool IsReady => nitro != null && nitro.IsFull && !IsActive && _cooldownRemaining <= 0f;
        public float CooldownRemaining => _cooldownRemaining;

        public event System.Action OnDhamakaStarted;
        public event System.Action OnDhamakaEnded;

        private float _cooldownRemaining;
        private Coroutine _burstRoutine;

        private void Awake()
        {
            if (nitro == null) nitro = GetComponent<NitroSystem>();
            if (car == null) car = GetComponent<Driving.ArcadeCarController>();
            EventBus.Subscribe<Driving.DhamakaRequestedEvent>(HandleDhamakaRequested);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<Driving.DhamakaRequestedEvent>(HandleDhamakaRequested);
        }

        private void Update()
        {
            if (_cooldownRemaining > 0f) _cooldownRemaining -= Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.B)) TryTrigger();
        }

        private void HandleDhamakaRequested(Driving.DhamakaRequestedEvent e) => TryTrigger();

        public bool TryTrigger()
        {
            if (!IsReady) return false;
            if (_burstRoutine != null) StopCoroutine(_burstRoutine);
            _burstRoutine = StartCoroutine(BurstRoutine());
            return true;
        }

        private IEnumerator BurstRoutine()
        {
            IsActive = true;
            nitro.ConsumeAll();
            if (car != null) car.NitroBoostMultiplier = boostMultiplier;
            if (raceCamera != null) raceCamera.AddShakeImpulse(1.2f);
            if (shockwavePrefab != null) Instantiate(shockwavePrefab, transform.position, Quaternion.identity);
            if (ServiceLocator.TryGet<Services.IAudioService>(out var audio) && dhamakaSound != null) audio.PlaySFX(dhamakaSound, 1f, 0.9f);
            PushNearbyRivals();
            EventBus.Publish(new DhamakaEvent(true, shockwaveRadius));
            OnDhamakaStarted?.Invoke();
            yield return new WaitForSeconds(burstDurationSeconds);
            IsActive = false;
            if (car != null) car.NitroBoostMultiplier = 1f;
            _cooldownRemaining = cooldownSeconds;
            EventBus.Publish(new DhamakaEvent(false, 0f));
            OnDhamakaEnded?.Invoke();
        }

        private void PushNearbyRivals()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, shockwaveRadius);
            foreach (var hit in hits)
            {
                if (hit.transform == transform) continue;
                var target = hit.GetComponentInParent<Driving.ITakedownTarget>();
                if (target == null || target.IsWrecked) continue;
                Vector3 dir = (hit.transform.position - transform.position);
                dir.y = 0.2f;
                target.ApplyShockwave(dir.normalized, shockwaveForce);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, shockwaveRadius);
        }
    }

    public readonly struct DhamakaEvent { public readonly bool Started; public readonly float Radius; public DhamakaEvent(bool s, float r) { Started = s; Radius = r; } }
}
