using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DesiDrift.VFX
{
    /// <summary>
    /// URP Volume presets for the valley: Day, Golden Hour, Night Neon and
    /// Rain. Each preset is plain data; Apply writes it into a Volume's
    /// profile (creating the overrides if they are missing), and BlendTo
    /// lerps between two presets over a duration. The Volume component lives
    /// on the race/hub camera rig; this script never assumes a specific
    /// profile asset exists, so it works in a fresh URP project.
    /// </summary>
    public class PostProcessPresets : MonoBehaviour
    {
        public enum PresetName { Day, GoldenHour, NightNeon, Rain }

        [System.Serializable]
        public struct Preset
        {
            public Color skyTint;
            public float exposure;
            public float saturation;
            public float contrast;
            public float bloomIntensity;
            public float bloomThreshold;
            public float vignetteIntensity;
            public float fogDensity;
            public Color fogColour;
            public float temperature;
        }

        public static readonly Preset DayPreset = new Preset
        {
            skyTint = new Color(0.62f, 0.8f, 1f), exposure = 0f, saturation = 8f, contrast = 4f,
            bloomIntensity = 0.35f, bloomThreshold = 1.1f, vignetteIntensity = 0.22f,
            fogDensity = 0.004f, fogColour = new Color(0.75f, 0.85f, 0.95f), temperature = 0f
        };

        public static readonly Preset GoldenHourPreset = new Preset
        {
            skyTint = new Color(1f, 0.72f, 0.45f), exposure = 0.15f, saturation = 18f, contrast = 8f,
            bloomIntensity = 0.85f, bloomThreshold = 0.9f, vignetteIntensity = 0.3f,
            fogDensity = 0.006f, fogColour = new Color(1f, 0.75f, 0.5f), temperature = 28f
        };

        public static readonly Preset NightNeonPreset = new Preset
        {
            skyTint = new Color(0.12f, 0.14f, 0.35f), exposure = -0.1f, saturation = 22f, contrast = 12f,
            bloomIntensity = 1.4f, bloomThreshold = 0.7f, vignetteIntensity = 0.42f,
            fogDensity = 0.008f, fogColour = new Color(0.08f, 0.09f, 0.22f), temperature = -12f
        };

        public static readonly Preset RainPreset = new Preset
        {
            skyTint = new Color(0.45f, 0.55f, 0.65f), exposure = -0.25f, saturation = -12f, contrast = 2f,
            bloomIntensity = 0.2f, bloomThreshold = 1.2f, vignetteIntensity = 0.32f,
            fogDensity = 0.014f, fogColour = new Color(0.55f, 0.62f, 0.7f), temperature = -6f
        };

        [SerializeField] private Volume volume;
        [SerializeField] private PresetName startingPreset = PresetName.Day;
        [SerializeField] private float defaultBlendDuration = 2f;

        private Preset _current;
        private Coroutine _blendRoutine;

        public Preset Current => _current;

        public static Preset GetPreset(PresetName name) => name switch
        {
            PresetName.GoldenHour => GoldenHourPreset,
            PresetName.NightNeon => NightNeonPreset,
            PresetName.Rain => RainPreset,
            _ => DayPreset,
        };

        private void Awake()
        {
            if (volume == null) volume = GetComponent<Volume>();
            if (volume == null)
            {
                volume = gameObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
            _current = GetPreset(startingPreset);
            Apply(_current);
        }

        public void ApplyPreset(PresetName name)
        {
            var preset = GetPreset(name);
            if (_blendRoutine != null) StopCoroutine(_blendRoutine);
            _blendRoutine = StartCoroutine(BlendRoutine(_current, preset, defaultBlendDuration));
        }

        public void ApplyPresetImmediate(PresetName name)
        {
            if (_blendRoutine != null) StopCoroutine(_blendRoutine);
            _current = GetPreset(name);
            Apply(_current);
        }

        private IEnumerator BlendRoutine(Preset from, Preset to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _current = LerpPreset(from, to, t);
                Apply(_current);
                yield return null;
            }
            _current = to;
            Apply(_current);
            _blendRoutine = null;
        }

        public static Preset LerpPreset(Preset a, Preset b, float t) => new Preset
        {
            skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
            exposure = Mathf.Lerp(a.exposure, b.exposure, t),
            saturation = Mathf.Lerp(a.saturation, b.saturation, t),
            contrast = Mathf.Lerp(a.contrast, b.contrast, t),
            bloomIntensity = Mathf.Lerp(a.bloomIntensity, b.bloomIntensity, t),
            bloomThreshold = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, t),
            vignetteIntensity = Mathf.Lerp(a.vignetteIntensity, b.vignetteIntensity, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            fogColour = Color.Lerp(a.fogColour, b.fogColour, t),
            temperature = Mathf.Lerp(a.temperature, b.temperature, t),
        };

        private void Apply(Preset preset)
        {
            var profile = volume.profile;
            if (!profile.TryGet(out ColorAdjustments colour)) colour = profile.Add<ColorAdjustments>();
            colour.postExposure.value = preset.exposure;
            colour.saturation.value = preset.saturation;
            colour.contrast.value = preset.contrast;

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>();
            bloom.intensity.value = preset.bloomIntensity;
            bloom.threshold.value = preset.bloomThreshold;

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>();
            vignette.intensity.value = preset.vignetteIntensity;

            if (!profile.TryGet(out WhiteBalance whiteBalance)) whiteBalance = profile.Add<WhiteBalance>();
            whiteBalance.temperature.value = preset.temperature;

            RenderSettings.fog = true;
            RenderSettings.fogDensity = preset.fogDensity;
            RenderSettings.fogColor = preset.fogColour;
        }
    }
}
