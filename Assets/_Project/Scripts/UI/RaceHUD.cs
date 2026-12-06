using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DesiDrift.Core;
using DesiDrift.Driving;
using DesiDrift.Nitro;
using DesiDrift.Services;

namespace DesiDrift.UI
{
    public class RaceHUD : MonoBehaviour
    {
        [Header("Wiring - set in Race scene")]
        public ArcadeCarController playerCar;
        public NitroSystem nitro;
        public PerfectBurn perfectBurn;
        public DhamakaBurst dhamaka;
        public DriftSystem drift;
        public TakedownSystem takedown;

        [Header("Speedometer")]
        public TextMeshProUGUI speedText;
        public TextMeshProUGUI speedUnitText;
        public Image speedNeedle;

        [Header("Drift")]
        public Image driftChargeFill;
        public TextMeshProUGUI driftScoreText;
        public GameObject driftBanner;

        [Header("Score / Takedowns")]
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI takedownText;
        public TextMeshProUGUI positionText;
        public TextMeshProUGUI lapText;

        [Header("Popups")]
        public TextMeshProUGUI popupText;
        public float popupDuration = 1.6f;

        [Header("Module 9 - timer, nitro gauge, minimap, touch buttons")]
        public TextMeshProUGUI timerText;
        public Image nitroFill;
        public RectTransform minimapRoot;
        public GameObject minimapDotPrefab;
        public float minimapRadius = 120f;
        public Button nitroButton;
        public Button driftButton;
        public Button pauseButton;

        public NitroHUD nitroHud;
        private float _popupTimer;
        private float _raceTime;
        private bool _timerRunning;
        private IInputService _input;
        private readonly List<RectTransform> _minimapDots = new List<RectTransform>();

        public float RaceTime => _raceTime;
        public void StartTimer() { _raceTime = 0f; _timerRunning = true; }
        public void StopTimer() => _timerRunning = false;

        public void SetNitro(float fill01)
        {
            if (nitroFill != null) nitroFill.fillAmount = Mathf.Clamp01(fill01);
        }

        public void SetDriftScore(int score)
        {
            if (driftScoreText != null) driftScoreText.text = score.ToString("N0");
        }

        public void ShowTakedownPopup(string message) => ShowPopup(message);

        /// <summary>positions01: 0-1 track coordinates, index 0 is the player.</summary>
        public void UpdateMinimap(List<Vector2> positions01)
        {
            if (minimapRoot == null || positions01 == null) return;
            while (_minimapDots.Count < positions01.Count)
            {
                var dot = minimapDotPrefab != null
                    ? Instantiate(minimapDotPrefab, minimapRoot)
                    : CreateMinimapDot();
                _minimapDots.Add(dot.GetComponent<RectTransform>());
            }
            for (int i = 0; i < _minimapDots.Count; i++)
            {
                bool active = i < positions01.Count;
                _minimapDots[i].gameObject.SetActive(active);
                if (!active) continue;
                var p = positions01[i];
                _minimapDots[i].anchoredPosition = new Vector2((p.x - 0.5f) * minimapRadius * 2f, (p.y - 0.5f) * minimapRadius * 2f);
                var img = _minimapDots[i].GetComponent<Image>();
                if (img != null) img.color = i == 0 ? new Color(0.95f, 0.62f, 0.10f) : Color.white;
            }
        }

        private GameObject CreateMinimapDot()
        {
            var go = new GameObject("MinimapDot");
            go.transform.SetParent(minimapRoot, false);
            go.AddComponent<Image>().color = Color.white;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(18, 18);
            return go;
        }

        private void Awake()
        {
            ServiceLocator.TryGet(out _input);
            nitroButton?.onClick.AddListener(() => _input?.TapNitro());
            driftButton?.onClick.AddListener(() => _input?.TapDrift());
            pauseButton?.onClick.AddListener(() => _input?.PressPause());
            if (nitroHud != null && nitro != null) nitroHud.Bind(nitro, perfectBurn, dhamaka);
            EventBus.Subscribe<TakedownEvent>(HandleTakedown);
            EventBus.Subscribe<StuntEvent>(HandleStunt);
            EventBus.Subscribe<DriftRewardEvent>(HandleDriftReward);
            EventBus.Subscribe<PerfectBurnEvent>(HandlePerfectBurn);
            EventBus.Subscribe<DhamakaEvent>(HandleDhamaka);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<TakedownEvent>(HandleTakedown);
            EventBus.Unsubscribe<StuntEvent>(HandleStunt);
            EventBus.Unsubscribe<DriftRewardEvent>(HandleDriftReward);
            EventBus.Unsubscribe<PerfectBurnEvent>(HandlePerfectBurn);
            EventBus.Unsubscribe<DhamakaEvent>(HandleDhamaka);
        }

        private void Update()
        {
            if (playerCar != null)
            {
                if (speedText != null) speedText.text = Mathf.RoundToInt(playerCar.SpeedKmh).ToString();
                if (speedNeedle != null) speedNeedle.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, playerCar.SpeedNormalized));
            }
            if (drift != null)
            {
                if (driftChargeFill != null) driftChargeFill.fillAmount = drift.ChargeNormalized;
                if (driftBanner != null) driftBanner.SetActive(drift.IsCharging);
                if (driftScoreText != null) driftScoreText.text = drift.IsCharging ? $"+{Mathf.RoundToInt(drift.CurrentDriftScore)}" : "";
            }
            if (_popupTimer > 0f)
            {
                _popupTimer -= Time.deltaTime;
                if (_popupTimer <= 0f && popupText != null) popupText.text = "";
            }
            if (_timerRunning)
            {
                _raceTime += Time.deltaTime;
                if (timerText != null) timerText.text = UIManager.FormatTime(_raceTime);
            }
            if (nitro != null) SetNitro(nitro.TankNormalized);
        }

        public void SetPosition(int position, int totalRacers)
        {
            if (positionText != null) positionText.text = $"{position}/{totalRacers}";
        }

        public void SetLap(int lap, int totalLaps)
        {
            if (lapText != null) lapText.text = $"LAP {lap}/{totalLaps}";
        }

        public void SetScore(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString("N0");
        }

        private void ShowPopup(string text)
        {
            if (popupText == null) return;
            popupText.text = text;
            _popupTimer = popupDuration;
        }

        private void HandleTakedown(TakedownEvent e)
        {
            ShowPopup($"TAKEDOWN! {e.RivalName}  +{e.Score}");
            if (takedownText != null) takedownText.text = $"TAKEDOWNS {e.TotalTakedowns}";
            if (takedown != null) SetScore(takedown.TotalScore);
        }

        private void HandleStunt(StuntEvent e) => ShowPopup($"{e.StuntName}!  +{e.Score}");
        private void HandleDriftReward(DriftRewardEvent e) => ShowPopup($"DRIFT +{Mathf.RoundToInt(e.Score)}  •  +{Mathf.RoundToInt(e.NitroGained)} NITRO");
        private void HandlePerfectBurn(PerfectBurnEvent e) { if (e.Success) ShowPopup("PERFECT BURN!"); }
        private void HandleDhamaka(DhamakaEvent e) { if (e.Started) ShowPopup("DHAMAKA!"); }
    }
}
