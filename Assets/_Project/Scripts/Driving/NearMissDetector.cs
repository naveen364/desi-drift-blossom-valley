using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Driving
{
    public class NearMissDetector : MonoBehaviour
    {
        [Header("Wiring")]
        public ArcadeCarController playerCar;
        public TakedownSystem takedown;

        [Header("Tuning")]
        public float nearMissDistance = 2.6f;
        public float minOvertakeSpeedKmh = 40f;
        public float cooldownSeconds = 2f;
        public LayerMask rivalMask = ~0;

        private readonly Dictionary<ITakedownTarget, float> _lastReward = new Dictionary<ITakedownTarget, float>();
        private float _lastNearMissTime = -10f;

        private void Awake()
        {
            if (playerCar == null) playerCar = GetComponent<ArcadeCarController>();
            if (takedown == null) takedown = GetComponent<TakedownSystem>();
        }

        private void Update()
        {
            if (playerCar == null || playerCar.SpeedKmh < minOvertakeSpeedKmh) return;
            if (Time.time - _lastNearMissTime < cooldownSeconds) return;
            Collider[] hits = Physics.OverlapSphere(transform.position, nearMissDistance, rivalMask, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.transform == transform) continue;
                var target = hit.GetComponentInParent<ITakedownTarget>();
                if (target == null || target.IsWrecked) continue;
                if (_lastReward.TryGetValue(target, out float last) && Time.time - last < cooldownSeconds) continue;
                float closingSpeed = playerCar.SpeedKmh - target.SpeedKmh;
                if (closingSpeed < 5f) continue;
                _lastReward[target] = Time.time;
                _lastNearMissTime = Time.time;
                float distance = Vector3.Distance(transform.position, hit.transform.position);
                takedown?.RegisterNearMiss(target, distance);
                return;
            }
        }
    }
}
