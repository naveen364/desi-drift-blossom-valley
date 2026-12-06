using System;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.World
{
    public class PhotoSpot : MonoBehaviour
    {
        [Header("Spot")]
        [SerializeField] private string spotId = "photo_01";
        [SerializeField] private string displayName = "Blossom Avenue Viewpoint";
        [SerializeField] private int rewardCoins = 100;
        [SerializeField] private Vector3 cameraDirection = new Vector3(0f, 0.15f, 1f);
        [SerializeField] private float framingRadius = 8f;
        [SerializeField] private float requiredStillSeconds = 1.5f;

        [Header("Prompt UI")]
        [SerializeField] private GameObject promptUI;

        public bool IsDiscovered { get; private set; }
        public bool IsPlayerInSpot { get; private set; }
        public event Action<PhotoSpot> OnDiscovered;
        public event Action<PhotoSpot> OnPlayerEntered;
        public event Action<PhotoSpot> OnPlayerExited;

        private Transform _player;
        private Rigidbody _playerRb;
        private float _stillTimer;
        private Camera _photoCamera;

        private void Awake()
        {
            IsDiscovered = PlayerPrefs.GetInt("photo_" + spotId, 0) == 1;
            if (promptUI != null) promptUI.SetActive(false);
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
            if (_player == null) return;
            bool inside = Vector3.Distance(_player.position, transform.position) < framingRadius;
            if (inside && !IsPlayerInSpot) { IsPlayerInSpot = true; OnPlayerEntered?.Invoke(this); if (promptUI != null) promptUI.SetActive(true); }
            if (!inside && IsPlayerInSpot) { IsPlayerInSpot = false; _stillTimer = 0f; OnPlayerExited?.Invoke(this); if (promptUI != null) promptUI.SetActive(false); }
            if (!IsPlayerInSpot || IsDiscovered) return;
            float speed = _playerRb != null ? _playerRb.velocity.magnitude : 0f;
            if (speed < 0.5f) _stillTimer += Time.deltaTime; else _stillTimer = 0f;
            if (_stillTimer >= requiredStillSeconds) Discover();
        }

        public void Discover()
        {
            if (IsDiscovered) return;
            IsDiscovered = true;
            PlayerPrefs.SetInt("photo_" + spotId, 1);
            PlayerPrefs.Save();
            if (ServiceLocator.TryGet<IEconomyService>(out var economy)) economy.AddCoins(rewardCoins, "photo_" + spotId);
            Debug.Log($"[PhotoSpot] Discovered {displayName} (+{rewardCoins} coins)");
            OnDiscovered?.Invoke(this);
        }

        public void TakePhoto()
        {
            if (!IsPlayerInSpot) return;
            Discover();
            if (_photoCamera == null) _photoCamera = Camera.main;
            if (_photoCamera != null)
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, $"photo_{spotId}_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log($"[PhotoSpot] Photo saved to {path}");
            }
        }

        public Vector3 SuggestedCameraPosition() => transform.position + new Vector3(0f, 2.5f, -6f);
        public Quaternion SuggestedCameraRotation() => Quaternion.LookRotation(cameraDirection.normalized, Vector3.up);
    }
}
