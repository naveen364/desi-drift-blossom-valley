using UnityEngine;

namespace DesiDrift.Nitro
{
    public class PerfectBurn : MonoBehaviour
    {
        [Header("Timing Bar - 0 to 1, ping-pong")]
        public float cycleDurationSeconds = 1.6f;
        public float sweetSpotMin = 0.72f;
        public float sweetSpotMax = 0.92f;
        public float perfectDurationSeconds = 2f;
        public float perfectBoostMultiplier = 1.22f;

        public float TimingValue { get; private set; }
        public bool IsWindowOpen { get; private set; }
        public bool LastReleaseWasPerfect { get; private set; }

        public event System.Action<float> OnTimingChanged;
        public event System.Action<bool> OnReleaseEvaluated;

        private float _timer;

        public void BeginBurnWindow()
        {
            IsWindowOpen = true;
            _timer = 0f;
            TimingValue = 0f;
        }

        private void Update()
        {
            if (!IsWindowOpen) return;
            _timer += Time.deltaTime;
            float phase = (_timer % cycleDurationSeconds) / cycleDurationSeconds;
            TimingValue = phase < 0.5f ? phase * 2f : 2f - phase * 2f;
            OnTimingChanged?.Invoke(TimingValue);
        }

        public bool EvaluateRelease()
        {
            if (!IsWindowOpen) return false;
            IsWindowOpen = false;
            bool perfect = TimingValue >= sweetSpotMin && TimingValue <= sweetSpotMax;
            LastReleaseWasPerfect = perfect;
            OnReleaseEvaluated?.Invoke(perfect);
            return perfect;
        }

        public bool IsInSweetSpot() => TimingValue >= sweetSpotMin && TimingValue <= sweetSpotMax;
        public string FeedbackText() => LastReleaseWasPerfect ? "PERFECT BURN!" : "Burn ended";
    }
}
