using System.Collections;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Driving
{
    public class TakedownSystem : MonoBehaviour
    {
        [Header("Wiring")]
        public ArcadeCarController playerCar;
        public Nitro.NitroSystem nitro;

        [Header("Tuning")]
        public float minPlayerSpeedKmh = 70f;
        public float minSpeedAdvantageKmh = 18f;
        public float takedownCooldownSeconds = 1.2f;
        public int takedownScore = 150;
        public float takedownNitroReward = 25f;
        public float slowMoScale = 0.25f;
        public float slowMoDurationRealSeconds = 0.6f;
        public AudioClip takedownSting;

        public int TakedownCount { get; private set; }
        public int TotalScore { get; private set; }

        public event System.Action<string, int> OnTakedown;

        private float _lastTakedownTime = -10f;
        private IAudioService _audio;

        private void Awake()
        {
            if (playerCar == null) playerCar = GetComponent<ArcadeCarController>();
            if (nitro == null) nitro = GetComponent<Nitro.NitroSystem>();
            ServiceLocator.TryGet<IAudioService>(out _audio);
        }

        private void OnCollisionEnter(Collision collision)
        {
            TryTakedown(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryTakedown(other);
        }

        public bool TryTakedown(Component other)
        {
            if (other == null || playerCar == null) return false;
            if (Time.time - _lastTakedownTime < takedownCooldownSeconds) return false;
            var target = other.GetComponentInParent<ITakedownTarget>();
            if (target == null || target.IsWrecked) return false;
            if (playerCar.SpeedKmh < minPlayerSpeedKmh) return false;
            if (playerCar.SpeedKmh - target.SpeedKmh < minSpeedAdvantageKmh) return false;
            Vector3 toTarget = (other.transform.position - transform.position).normalized;
            float forwardDot = Vector3.Dot(transform.forward, toTarget);
            float sideDot = Mathf.Abs(Vector3.Dot(transform.right, toTarget));
            bool isRam = forwardDot > 0.35f || sideDot > 0.6f;
            if (!isRam) return false;
            ExecuteTakedown(target);
            return true;
        }

        public void ExecuteTakedown(ITakedownTarget target)
        {
            _lastTakedownTime = Time.time;
            TakedownCount++;
            TotalScore += takedownScore;
            target.Wreck(3.5f);
            if (nitro != null) nitro.AddNitro(takedownNitroReward, Nitro.NitroFillSource.Takedown);
            if (_audio != null && takedownSting != null) _audio.PlaySFX(takedownSting, 1f, 1f);
            EventBus.Publish(new TakedownEvent(target.DisplayName, takedownScore, TakedownCount));
            OnTakedown?.Invoke(target.DisplayName, takedownScore);
            StartCoroutine(SlowMoRoutine());
        }

        private IEnumerator SlowMoRoutine()
        {
            float savedScale = Time.timeScale;
            float savedFixed = Time.fixedDeltaTime;
            Time.timeScale = slowMoScale;
            Time.fixedDeltaTime = 0.02f * slowMoScale;
            yield return new WaitForSecondsRealtime(slowMoDurationRealSeconds);
            Time.timeScale = savedScale;
            Time.fixedDeltaTime = savedFixed;
        }

        public void RegisterNearMiss(ITakedownTarget target, float distanceMetres)
        {
            if (nitro != null && target != null && !target.IsWrecked)
                nitro.AddNitro(8f, Nitro.NitroFillSource.NearMiss);
            EventBus.Publish(new NearMissEvent(target != null ? target.DisplayName : "Rival", distanceMetres));
        }
    }

    public readonly struct TakedownEvent
    {
        public readonly string RivalName;
        public readonly int Score;
        public readonly int TotalTakedowns;
        public TakedownEvent(string name, int score, int total) { RivalName = name; Score = score; TotalTakedowns = total; }
    }

    public readonly struct NearMissEvent
    {
        public readonly string RivalName;
        public readonly float DistanceMetres;
        public NearMissEvent(string name, float distance) { RivalName = name; DistanceMetres = distance; }
    }
}
