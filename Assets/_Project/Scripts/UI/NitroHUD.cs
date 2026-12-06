using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DesiDrift.UI
{
    public class NitroHUD : MonoBehaviour
    {
        [Header("Gas Canister Gauge")]
        public Image canisterFill;
        public Image canisterBackground;
        public TextMeshProUGUI tankPercentText;
        public TextMeshProUGUI tierText;
        public GameObject dhamakaReadyGlow;
        public Image dhamakaButtonImage;

        [Header("Perfect Burn Bar")]
        public Image perfectBurnFill;
        public Image perfectBurnSweetSpot;
        public GameObject perfectBurnBarRoot;
        public TextMeshProUGUI perfectBurnText;

        [Header("Colours")]
        public Color lowColor = new Color(0.2f, 0.6f, 1f);
        public Color midColor = new Color(0.2f, 0.8f, 1f);
        public Color fullColor = new Color(1f, 0.55f, 0.1f);
        public Color perfectColor = new Color(1f, 0.85f, 0.1f);

        private Nitro.NitroSystem _nitro;
        private Nitro.PerfectBurn _perfectBurn;
        private Nitro.DhamakaBurst _dhamaka;

        public void Bind(Nitro.NitroSystem nitro, Nitro.PerfectBurn perfectBurn, Nitro.DhamakaBurst dhamaka)
        {
            _nitro = nitro;
            _perfectBurn = perfectBurn;
            _dhamaka = dhamaka;
            if (_nitro != null)
            {
                _nitro.OnTankChanged += HandleTankChanged;
                _nitro.OnTankFull += HandleTankFull;
            }
            if (_perfectBurn != null)
            {
                _perfectBurn.OnTimingChanged += HandleTimingChanged;
                _perfectBurn.OnReleaseEvaluated += HandleReleaseEvaluated;
            }
            RefreshAll();
        }

        private void OnDestroy()
        {
            if (_nitro != null)
            {
                _nitro.OnTankChanged -= HandleTankChanged;
                _nitro.OnTankFull -= HandleTankFull;
            }
            if (_perfectBurn != null)
            {
                _perfectBurn.OnTimingChanged -= HandleTimingChanged;
                _perfectBurn.OnReleaseEvaluated -= HandleReleaseEvaluated;
            }
        }

        private void Update()
        {
            if (_dhamaka != null && dhamakaReadyGlow != null)
                dhamakaReadyGlow.SetActive(_dhamaka.IsReady);
            if (_dhamaka != null && dhamakaButtonImage != null)
                dhamakaButtonImage.color = _dhamaka.IsReady ? perfectColor : new Color(0.5f, 0.5f, 0.5f, 0.6f);
            if (_perfectBurn != null && perfectBurnBarRoot != null)
                perfectBurnBarRoot.SetActive(_perfectBurn.IsWindowOpen);
        }

        private void HandleTankChanged(float tank, float maxTank)
        {
            float n = Mathf.Clamp01(tank / Mathf.Max(maxTank, 1f));
            if (canisterFill != null)
            {
                canisterFill.fillAmount = n;
                canisterFill.color = n < 0.3f ? lowColor : n < 0.95f ? midColor : fullColor;
            }
            if (tankPercentText != null) tankPercentText.text = $"{Mathf.RoundToInt(n * 100f)}%";
        }

        private void HandleTankFull()
        {
            if (tankPercentText != null) tankPercentText.text = "DHAMAKA READY!";
        }

        private void HandleTimingChanged(float value)
        {
            if (perfectBurnFill != null) perfectBurnFill.fillAmount = value;
            if (perfectBurnFill != null) perfectBurnFill.color = value >= 0.72f && value <= 0.92f ? perfectColor : Color.white;
        }

        private void HandleReleaseEvaluated(bool perfect)
        {
            if (perfectBurnText != null)
            {
                perfectBurnText.text = perfect ? "PERFECT BURN!" : "";
                perfectBurnText.color = perfectColor;
            }
        }

        public void SetTier(int tier, float maxTank)
        {
            if (tierText != null) tierText.text = $"NITRO T{tier}  •  {Mathf.RoundToInt(maxTank)}";
        }

        private void RefreshAll()
        {
            if (_nitro != null) HandleTankChanged(_nitro.tank, _nitro.maxTank);
            if (_nitro != null && _nitro.car != null) SetTier(_nitro.car.Stats.NitroTier, _nitro.maxTank);
        }
    }
}
