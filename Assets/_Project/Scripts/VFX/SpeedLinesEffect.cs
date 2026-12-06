using UnityEngine;
using UnityEngine.UI;

namespace DesiDrift.VFX
{
    /// <summary>
    /// Speed lines at high speed / nitro. Builds its own radial streak
    /// texture in code (no imported texture needed) and draws it on a
    /// full-screen UI Image whose alpha and rotation speed follow the
    /// car's normalised speed. Works on any Canvas; assign a Canvas in the
    /// inspector or let it find the race HUD canvas at runtime.
    /// </summary>
    public class SpeedLinesEffect : MonoBehaviour
    {
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private Color lineColour = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private float fadeSpeed = 4f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float visibleAboveSpeed = 0.55f;

        private Image _image;
        private RectTransform _rect;
        private float _displayAlpha;
        private float _targetAlpha;
        private float _speed01;

        public float Speed01 { get => _speed01; set => _speed01 = Mathf.Clamp01(value); }

        private void Awake()
        {
            if (targetCanvas == null) targetCanvas = FindObjectOfType<Canvas>();
            var go = new GameObject("SpeedLines");
            go.transform.SetParent(targetCanvas != null ? targetCanvas.transform : transform, false);
            _rect = go.AddComponent<RectTransform>();
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
            _image = go.AddComponent<Image>();
            _image.texture = BuildRadialTexture(512, 72);
            _image.color = new Color(lineColour.r, lineColour.g, lineColour.b, 0f);
            _image.raycastTarget = false;
        }

        private Texture2D BuildRadialTexture(int size, int lineCount)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            Vector2 centre = new Vector2(size / 2f, size / 2f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x, y) - centre;
                    float dist = d.magnitude / (size / 2f);
                    float angle = Mathf.Atan2(d.y, d.x);
                    float line = Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * lineCount / 2f)), 24f);
                    float edge = Mathf.SmoothStep(0.45f, 0.9f, dist) * (1f - Mathf.SmoothStep(0.95f, 1f, dist));
                    float alpha = line * edge * 0.9f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>Call every frame: speed01 0..1, nitroBoost adds extra alpha.</summary>
        public void SetSpeed(float speed01, bool nitroActive)
        {
            _speed01 = Mathf.Clamp01(speed01);
            float target = _speed01 < visibleAboveSpeed ? 0f : Mathf.InverseLerp(visibleAboveSpeed, 1f, _speed01);
            if (nitroActive) target = Mathf.Min(1f, target + 0.35f);
            _targetAlpha = target;
        }

        private void Update()
        {
            _displayAlpha = Mathf.Lerp(_displayAlpha, _targetAlpha, Time.deltaTime * fadeSpeed);
            var c = _image.color;
            c.a = _displayAlpha * lineColour.a;
            _image.color = c;
            if (_displayAlpha > 0.01f)
            {
                _rect.Rotate(0f, 0f, rotationSpeed * _displayAlpha * Time.deltaTime);
            }
        }

        public void Hide()
        {
            _targetAlpha = 0f;
            _displayAlpha = 0f;
            _image.color = new Color(lineColour.r, lineColour.g, lineColour.b, 0f);
        }
    }
}
