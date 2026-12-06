using UnityEngine;
using DesiDrift.Core;

namespace DesiDrift.Driving
{
    public class StuntSystem : MonoBehaviour
    {
        [Header("Wiring")]
        public ArcadeCarController car;
        public Nitro.NitroSystem nitro;

        [Header("Tuning")]
        public float minAirTimeForStunt = 0.45f;
        public float spinThresholdDeg = 300f;
        public float rollThresholdDeg = 300f;
        public float spinNitroReward = 22f;
        public float rollNitroReward = 30f;
        public float airTimeNitroPerSecond = 10f;
        public int spinScore = 200;
        public int rollScore = 300;

        public float AccumulatedYawDeg { get; private set; }
        public float AccumulatedRollDeg { get; private set; }
        public int StuntCount { get; private set; }
        public int TotalStuntScore { get; private set; }

        public event System.Action<string, int, float> OnStunt;

        private Quaternion _lastRotation;
        private bool _wasAirborne;
        private float _airTimeAtTakeoff;

        private void Awake()
        {
            if (car == null) car = GetComponent<ArcadeCarController>();
            if (nitro == null) nitro = GetComponent<Nitro.NitroSystem>();
            if (car != null)
            {
                car.OnBecameAirborne += HandleTakeoff;
                car.OnLanded += HandleLanding;
            }
        }

        private void OnDestroy()
        {
            if (car != null)
            {
                car.OnBecameAirborne -= HandleTakeoff;
                car.OnLanded -= HandleLanding;
            }
        }

        private void FixedUpdate()
        {
            if (car == null || !car.IsAirborne) return;
            Quaternion delta = transform.rotation * Quaternion.Inverse(_lastRotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 worldAxis = transform.TransformDirection(axis);
            AccumulatedYawDeg += angle * Mathf.Abs(Vector3.Dot(worldAxis, Vector3.up));
            AccumulatedRollDeg += angle * Mathf.Abs(Vector3.Dot(worldAxis, transform.forward));
            _lastRotation = transform.rotation;
        }

        private void HandleTakeoff()
        {
            _wasAirborne = true;
            _airTimeAtTakeoff = Time.time;
            AccumulatedYawDeg = 0f;
            AccumulatedRollDeg = 0f;
            _lastRotation = transform.rotation;
        }

        private void HandleLanding(float airTime)
        {
            if (!_wasAirborne) return;
            _wasAirborne = false;
            bool didSpin = Mathf.Abs(AccumulatedYawDeg) >= spinThresholdDeg;
            bool didRoll = Mathf.Abs(AccumulatedRollDeg) >= rollThresholdDeg;
            if (airTime >= minAirTimeForStunt && nitro != null)
                nitro.AddNitro(airTime * airTimeNitroPerSecond, Nitro.NitroFillSource.AirTime);
            if (didRoll)
            {
                StuntCount++;
                TotalStuntScore += rollScore;
                if (nitro != null) nitro.AddNitro(rollNitroReward, Nitro.NitroFillSource.Stunt);
                EventBus.Publish(new StuntEvent("Barrel Roll", rollScore, rollNitroReward));
                OnStunt?.Invoke("Barrel Roll", rollScore, rollNitroReward);
            }
            else if (didSpin)
            {
                StuntCount++;
                TotalStuntScore += spinScore;
                if (nitro != null) nitro.AddNitro(spinNitroReward, Nitro.NitroFillSource.Stunt);
                EventBus.Publish(new StuntEvent("360 Spin", spinScore, spinNitroReward));
                OnStunt?.Invoke("360 Spin", spinScore, spinNitroReward);
            }
            AccumulatedYawDeg = 0f;
            AccumulatedRollDeg = 0f;
        }
    }

    public readonly struct StuntEvent
    {
        public readonly string StuntName;
        public readonly int Score;
        public readonly float NitroGained;
        public StuntEvent(string name, int score, float nitro) { StuntName = name; Score = score; NitroGained = nitro; }
    }
}
