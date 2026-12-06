using System.Collections;
using UnityEngine;

namespace DesiDrift.Nitro
{
    [RequireComponent(typeof(Collider))]
    public class NitroPad : MonoBehaviour
    {
        [Header("Pad")]
        public float nitroAmount = 35f;
        public float smallBoostMs = 4f;
        public float boostDurationSeconds = 0.8f;
        public float cooldownSeconds = 3f;
        public Renderer padRenderer;
        public Color readyColor = new Color(0.2f, 0.7f, 1f);
        public Color coolingColor = new Color(0.35f, 0.35f, 0.4f);
        public GameObject padFxPrefab;

        private bool _onCooldown;
        private Material _materialInstance;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
            if (padRenderer != null)
            {
                _materialInstance = padRenderer.material;
                _materialInstance.color = readyColor;
                _materialInstance.EnableKeyword("_EMISSION");
                _materialInstance.SetColor("_EmissionColor", readyColor * 1.5f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_onCooldown) return;
            var nitro = other.GetComponentInParent<NitroSystem>();
            if (nitro == null) return;
            var car = other.GetComponentInParent<Driving.ArcadeCarController>();
            nitro.AddNitro(nitroAmount, NitroFillSource.NitroPad);
            if (car != null) car.AddSpeedBoost(smallBoostMs, boostDurationSeconds);
            if (padFxPrefab != null) Instantiate(padFxPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            StartCoroutine(CooldownRoutine());
        }

        private IEnumerator CooldownRoutine()
        {
            _onCooldown = true;
            SetPadColor(coolingColor);
            yield return new WaitForSeconds(cooldownSeconds);
            _onCooldown = false;
            SetPadColor(readyColor);
        }

        private void SetPadColor(Color c)
        {
            if (_materialInstance == null) return;
            _materialInstance.color = c;
            _materialInstance.SetColor("_EmissionColor", c * 1.5f);
        }
    }
}
