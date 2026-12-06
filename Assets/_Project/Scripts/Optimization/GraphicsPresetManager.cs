using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Optimization
{
    /// <summary>
    /// Graphics presets for mid-range Android. Low = 30 FPS, Medium = 60 FPS
    /// with scaled resolution, High = 60 FPS full quality. AutoDetect uses
    /// SystemInfo (RAM, CPU cores, GPU memory) so a 4 GB phone never starts
    /// on High. The preset is persisted in SaveService.graphicsPreset when
    /// available, otherwise in PlayerPrefs, so it survives reinstalls of
    /// the settings screen.
    /// </summary>
    public class GraphicsPresetManager : MonoBehaviour
    {
        public enum GraphicsPreset { Low, Medium, High }

        [System.Serializable]
        public struct PresetSettings
        {
            public int targetFrameRate;
            public float renderScale;
            public int msaaSamples;
            public bool shadowsEnabled;
            public ShadowResolution shadowResolution;
            public int shadowDistance;
            public int particleMultiplierPercent;
            public int textureQuality;
            public bool bloomEnabled;
            public int maxPixelLights;
        }

        public static readonly PresetSettings LowPreset = new PresetSettings
        {
            targetFrameRate = 30, renderScale = 0.65f, msaaSamples = 0,
            shadowsEnabled = false, shadowResolution = ShadowResolution.Low, shadowDistance = 30,
            particleMultiplierPercent = 40, textureQuality = 2, bloomEnabled = false, maxPixelLights = 1
        };

        public static readonly PresetSettings MediumPreset = new PresetSettings
        {
            targetFrameRate = 60, renderScale = 0.8f, msaaSamples = 2,
            shadowsEnabled = true, shadowResolution = ShadowResolution.Medium, shadowDistance = 60,
            particleMultiplierPercent = 70, textureQuality = 1, bloomEnabled = true, maxPixelLights = 2
        };

        public static readonly PresetSettings HighPreset = new PresetSettings
        {
            targetFrameRate = 60, renderScale = 1f, msaaSamples = 4,
            shadowsEnabled = true, shadowResolution = ShadowResolution.High, shadowDistance = 100,
            particleMultiplierPercent = 100, textureQuality = 0, bloomEnabled = true, maxPixelLights = 4
        };

        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Medium;
        public PresetSettings CurrentSettings { get; private set; } = MediumPreset;

        public static PresetSettings GetSettings(GraphicsPreset preset) => preset switch
        {
            GraphicsPreset.Low => LowPreset,
            GraphicsPreset.High => HighPreset,
            _ => MediumPreset,
        };

        /// <summary>RAM &lt;= 3 GB or 4 cores = Low, 4-6 GB = Medium, 8 GB+ and 8 cores = High.</summary>
        public static GraphicsPreset AutoDetectPreset()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            int gpuMb = SystemInfo.graphicsMemorySize;
            bool isLowGpu = SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3 && gpuMb > 0 && gpuMb < 1024;
            if (ramMb <= 3072 || cores <= 4 || isLowGpu) return GraphicsPreset.Low;
            if (ramMb >= 8192 && cores >= 8 && gpuMb >= 2048) return GraphicsPreset.High;
            return GraphicsPreset.Medium;
        }

        private void Awake()
        {
            int saved = LoadSavedPreset();
            var preset = (GraphicsPreset)Mathf.Clamp(saved, 0, 2);
            ApplyPreset(preset);
        }

        private int LoadSavedPreset()
        {
            if (ServiceLocator.TryGet<ISaveService>(out var save)) return save.Data.graphicsPreset;
            return PlayerPrefs.GetInt("graphics_preset", (int)AutoDetectPreset());
        }

        private void SavePreset(GraphicsPreset preset)
        {
            if (ServiceLocator.TryGet<ISaveService>(out var save))
            {
                save.Data.graphicsPreset = (int)preset;
                _ = save.SaveAsync();
            }
            else
            {
                PlayerPrefs.SetInt("graphics_preset", (int)preset);
                PlayerPrefs.Save();
            }
        }

        public void ApplyPreset(GraphicsPreset preset)
        {
            CurrentPreset = preset;
            CurrentSettings = GetSettings(preset);
            var s = CurrentSettings;

            Application.targetFrameRate = s.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = s.msaaSamples;
            QualitySettings.shadows = s.shadowsEnabled ? ShadowQuality.HardOnly : ShadowQuality.Disable;
            QualitySettings.shadowResolution = s.shadowResolution;
            QualitySettings.shadowDistance = s.shadowDistance;
            QualitySettings.masterTextureLimit = s.textureQuality;
            QualitySettings.pixelLightCount = s.maxPixelLights;
            QualitySettings.particleRaycastBudget = s.particleMultiplierPercent * 4;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = s.renderScale;
                urp.msaaSampleCount = s.msaaSamples;
                urp.shadowDistance = s.shadowDistance;
                urp.supportsHDR = preset == GraphicsPreset.High;
            }
            else
            {
                ScalableBufferManager.ResizeBuffers(s.renderScale, s.renderScale);
            }

            SavePreset(preset);
            Debug.Log($"[Graphics] Preset {preset}: {s.targetFrameRate} FPS, renderScale {s.renderScale}, MSAA {s.msaaSamples}, textures limit {s.textureQuality}");
        }

        public void ApplyAutoDetected() => ApplyPreset(AutoDetectPreset());
    }
}
