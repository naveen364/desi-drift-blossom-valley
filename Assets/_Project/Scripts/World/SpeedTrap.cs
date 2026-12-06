using System;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.World
{
    public class SpeedTrap : MonoBehaviour
    {
        [Header("Trap")]
        [SerializeField] private string trapId = "speedtrap_01";
        [SerializeField] private string displayName = "Avenue Speed Trap";
        [SerializeField] private float targetSpeedKmh = 160f;
        [SerializeField] private int rewardCoins = 150;
        [SerializeField] private float cooldownSeconds = 5f;

        [Header("Detection")]
        [SerializeField] private float triggerRadius = 6f;
        [SerializeField] private float minSpeedToRecordKmh = 40f;

        public float BestSpeedKmh { get; private set; }
        public bool IsCompleted => BestSpeedKmh >= targetSpeedKmh;
        public event Action<SpeedTrap, float, bool> OnSpeedRecorded;

        private Transform _player;
        private Rigidbody _playerRb;
        private float _cooldown;

        private void Awake()
        {
            BestSpeedKmh = PlayerPrefs.GetFloat("speedtrap_best_" + trapId, 0f);
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) SetPlayer(player.transform);
        }

        public void SetPlayer(Transform player)
        {
            _player = player;
            _playerRb = player != null ? player.GetComponent<Rigidbody>() : null;
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (_player == null || _playerRb == null || _cooldown > 0f) return;
            if (Vector3.Distance(_player.position, transform.position) > triggerRadius) return;
            float kmh = _playerRb.velocity.magnitude * 3.6f;
            if (kmh < minSpeedToRecordKmh) return;
            _cooldown = cooldownSeconds;
            bool isNewBest = kmh > BestSpeedKmh;
            if (isNewBest)
            {
                BestSpeedKmh = kmh;
                PlayerPrefs.SetFloat("speedtrap_best_" + trapId, kmh);
                PlayerPrefs.Save();
            }
            bool completedNow = kmh >= targetSpeedKmh && isNewBest;
            if (completedNow && ServiceLocator.TryGet<IEconomyService>(out var economy))
                economy.AddCoins(rewardCoins, "speedtrap_" + trapId);
            Debug.Log($"[SpeedTrap] {displayName}: {kmh:F0} km/h (best {BestSpeedKmh:F0}, target {targetSpeedKmh:F0})");
            OnSpeedRecorded?.Invoke(this, kmh, completedNow);
        }

        public string StatusText()
        {
            if (IsCompleted) return $"{displayName}: COMPLETE - Best {BestSpeedKmh:F0} km/h";
            return $"{displayName}: Best {BestSpeedKmh:F0} / {targetSpeedKmh:F0} km/h";
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, triggerRadius);
        }
    }
}
