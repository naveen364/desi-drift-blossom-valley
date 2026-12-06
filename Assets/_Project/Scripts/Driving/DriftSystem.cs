using UnityEngine;
using DesiDrift.Core;

namespace DesiDrift.Driving
{
    public class DriftSystem : MonoBehaviour
    {
        [Header("Wiring")]
        public ArcadeCarController car;
        public Nitro.NitroSystem nitro;

        [Header("Tuning")]
        public float chargeRatePerSecond = 34f;
        public float chargeAngleBonus = 0.6f;
        public float nitroPerFullCharge = 28f;
        public float minChargeForReward = 25f;
        public float scorePerSecond = 120f;
        public float driftBoostOnReleaseMs = 3f;
        public float driftBoostDuration = 0.7f;

        public float Charge { get; private set; }
        public float ChargeNormalized => Mathf.Clamp01(Charge / 100f);
        public bool IsCharging => car != null && car.IsDrifting;
        public float TotalDriftScore { get; private set; }
        public float CurrentDriftScore { get; private set; }

        public event System.Action<float> OnChargeChanged;
        public event System.Action<float, float> OnDriftEnded;

        private float _lastCharge = -1f;

        private void Awake()
        {
            if (car == null) car = GetComponent<ArcadeCarController>();
            if (nitro == null) nitro = GetComponent<Nitro.NitroSystem>();
            if (car != null) car.OnDriftStateChanged += HandleDriftStateChanged;
        }

        private void OnDestroy()
        {
            if (car != null) car.OnDriftStateChanged -= HandleDriftStateChanged;
        }

        private void Update()
        {
            if (car == null) return;
            if (car.IsDrifting)
            {
                float angleFactor = 1f + Mathf.Clamp01(Mathf.Abs(car.DriftAngleDeg) / 45f) * chargeAngleBonus;
                float speedFactor = Mathf.Clamp01(car.SpeedKmh / 160f);
                Charge = Mathf.Clamp(Charge + chargeRatePerSecond * angleFactor * (0.5f + speedFactor) * Time.deltaTime, 0f, 100f);
                float gained = scorePerSecond * angleFactor * Time.deltaTime;
                CurrentDriftScore += gained;
                TotalDriftScore += gained;
            }
            if (Mathf.Abs(Charge - _lastCharge) > 0.5f)
            {
                _lastCharge = Charge;
                OnChargeChanged?.Invoke(Charge);
            }
        }

        private void HandleDriftStateChanged(bool drifting)
        {
            if (drifting) return;
            float chargeAtEnd = Charge;
            float scoreAtEnd = CurrentDriftScore;
            if (chargeAtEnd >= minChargeForReward)
            {
                float nitroGain = nitroPerFullCharge * (chargeAtEnd / 100f);
                if (nitro != null) nitro.AddNitro(nitroGain, Nitro.NitroFillSource.Drift);
                if (car != null && chargeAtEnd >= 80f) car.AddSpeedBoost(driftBoostOnReleaseMs, driftBoostDuration);
                EventBus.Publish(new DriftRewardEvent(chargeAtEnd, nitroGain, scoreAtEnd));
            }
            OnDriftEnded?.Invoke(chargeAtEnd, scoreAtEnd);
            Charge = 0f;
            CurrentDriftScore = 0f;
        }

        public void ResetCharge()
        {
            Charge = 0f;
            CurrentDriftScore = 0f;
        }
    }

    public readonly struct DriftRewardEvent
    {
        public readonly float Charge;
        public readonly float NitroGained;
        public readonly float Score;
        public DriftRewardEvent(float charge, float nitro, float score) { Charge = charge; NitroGained = nitro; Score = score; }
    }
}
