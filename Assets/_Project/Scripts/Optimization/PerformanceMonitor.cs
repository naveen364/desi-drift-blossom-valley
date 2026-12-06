using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DesiDrift.Optimization
{
    /// <summary>
    /// Live FPS / frame-time monitor with thermal handling. Tracks a rolling
    /// average FPS and the worst frame time over the last second. If the
    /// average FPS stays below the target for a sustained window, it steps
    /// the URP render scale down in 0.1 increments (dynamic resolution) and
    /// recovers when headroom returns. Application.lowMemory triggers an
    /// immediate drop to the lowest safe scale and unloads unused assets.
    /// Attach once in the Boot scene; it survives scene loads.
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private float targetFps = 60f;
        [SerializeField] private float checkInterval = 2f;
        [SerializeField] private float lowFpsThreshold = 45f;
        [SerializeField] private float recoverFpsThreshold = 57f;

        [Header("Dynamic Resolution")]
        [SerializeField] private float minRenderScale = 0.5f;
        [SerializeField] private float maxRenderScale = 1f;
        [SerializeField] private float scaleStep = 0.1f;
        [SerializeField] private bool dynamicResolutionEnabled = true;

        private float _accumulatedTime;
        private int _framesInWindow;
        private float _fps;
        private float _worstFrameMs;
        private float _averageFrameMs;
        private float _currentRenderScale;
        private float _timeSinceCheck;
        private int _consecutiveLowWindows;
        private bool _thermalThrottled;

        public float Fps => _fps;
        public float AverageFrameMs => _averageFrameMs;
        public float WorstFrameMs => _worstFrameMs;
        public float CurrentRenderScale => _currentRenderScale;
        public bool IsThermalThrottled => _thermalThrottled;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            _currentRenderScale = urp != null ? urp.renderScale : 1f;
            _currentRenderScale = Mathf.Clamp(_currentRenderScale, minRenderScale, maxRenderScale);
            Application.lowMemory += OnLowMemory;
        }

        private void OnDestroy()
        {
            Application.lowMemory -= OnLowMemory;
        }

        private void OnLowMemory()
        {
            _thermalThrottled = true;
            SetRenderScale(minRenderScale);
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            Debug.LogWarning("[Performance] Low memory: render scale dropped to minimum, unused assets unloaded");
            StartCoroutine(ClearThermalFlagAfterDelay(10f));
        }

        private IEnumerator ClearThermalFlagAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            _thermalThrottled = false;
        }

        private void Update()
        {
            float frameMs = Time.unscaledDeltaTime * 1000f;
            _accumulatedTime += Time.unscaledDeltaTime;
            _framesInWindow++;
            _averageFrameMs = _averageFrameMs * 0.9f + frameMs * 0.1f;
            if (frameMs > _worstFrameMs) _worstFrameMs = frameMs;

            if (_accumulatedTime >= 1f)
            {
                _fps = _framesInWindow / _accumulatedTime;
                _framesInWindow = 0;
                _accumulatedTime = 0f;
                _worstFrameMs = 0f;
            }

            if (!dynamicResolutionEnabled || _thermalThrottled) return;
            _timeSinceCheck += Time.unscaledDeltaTime;
            if (_timeSinceCheck < checkInterval) return;
            _timeSinceCheck = 0f;

            if (_fps > 0f && _fps < lowFpsThreshold)
            {
                _consecutiveLowWindows++;
                if (_consecutiveLowWindows >= 2) SetRenderScale(_currentRenderScale - scaleStep);
            }
            else if (_fps >= recoverFpsThreshold)
            {
                _consecutiveLowWindows = 0;
                SetRenderScale(_currentRenderScale + scaleStep * 0.5f);
            }
            else
            {
                _consecutiveLowWindows = 0;
            }
        }

        private void SetRenderScale(float scale)
        {
            _currentRenderScale = Mathf.Clamp(scale, minRenderScale, maxRenderScale);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) urp.renderScale = _currentRenderScale;
            else ScalableBufferManager.ResizeBuffers(_currentRenderScale, _currentRenderScale);
        }

        public string GetReport()
        {
            return $"FPS {_fps:F1} | avg {_averageFrameMs:F1} ms | worst {_worstFrameMs:F1} ms | renderScale {_currentRenderScale:F2} | thermal {(_thermalThrottled ? "YES" : "no")}";
        }

        private void OnGUI()
        {
            if (!Debug.isDebugBuild) return;
            GUI.Label(new Rect(10, 10, 500, 24), GetReport());
        }
    }
}
