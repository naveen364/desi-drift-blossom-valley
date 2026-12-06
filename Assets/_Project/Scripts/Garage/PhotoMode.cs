using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DesiDrift.Garage
{
    /// <summary>
    /// Module 4: photo mode. Free orbit camera, 6 colour filters built at
    /// runtime on a URP Volume (no preset asset required, but if a VolumeProfile
    /// is assigned it is used instead), hide/show UI, screenshot to PNG.
    /// Enter with the Photo button in the garage; exit with the same button.
    /// </summary>
    public enum PhotoFilter
    {
        None,
        GoldenHour,
        BlossomPink,
        NeonNight,
        MonsoonCool,
        Vintage
    }

    public class PhotoMode : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private Camera photoCamera;
        [SerializeField] private Transform photoTarget;
        [SerializeField] private float orbitDistance = 7f;
        [SerializeField] private float orbitHeight = 2f;
        [SerializeField] private float orbitSpeed = 40f;
        [SerializeField] private float zoomSpeed = 2f;

        [Header("UI / Volume")]
        [SerializeField] private Canvas uiCanvasToHide;
        [SerializeField] private Volume volume;
        [SerializeField] private VolumeProfile filterProfile;

        private Camera _mainCamera;
        private float _orbitAngle;
        private PhotoFilter _currentFilter = PhotoFilter.None;
        private ColorAdjustments _colorAdjustments;
        private Vignette _vignette;
        private Bloom _bloom;
        private bool _isActive;
        private Vector2 _lastTouchPos;
        private bool _touching;

        public bool IsActive => _isActive;
        public PhotoFilter CurrentFilter => _currentFilter;

        private void Awake()
        {
            _mainCamera = Camera.main;
            if (photoCamera == null) photoCamera = _mainCamera;
            if (volume == null) volume = FindObjectOfType<Volume>();
            EnsureVolumeOverrides();
        }

        private void EnsureVolumeOverrides()
        {
            if (volume == null) return;
            if (volume.profile == null) volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            if (filterProfile != null) { volume.profile = filterProfile; }
            if (!volume.profile.TryGet(out _colorAdjustments)) _colorAdjustments = volume.profile.Add<ColorAdjustments>();
            if (!volume.profile.TryGet(out _vignette)) _vignette = volume.profile.Add<Vignette>();
            if (!volume.profile.TryGet(out _bloom)) _bloom = volume.profile.Add<Bloom>();
            _colorAdjustments.active = true;
            _vignette.active = true;
            _bloom.active = true;
        }

        public void EnterPhotoMode()
        {
            if (_isActive) return;
            _isActive = true;
            if (uiCanvasToHide != null) uiCanvasToHide.gameObject.SetActive(false);
            if (photoCamera != null) photoCamera.gameObject.SetActive(true);
            if (_mainCamera != null && _mainCamera != photoCamera) _mainCamera.gameObject.SetActive(false);
            _orbitAngle = 0f;
            ApplyFilter(_currentFilter);
            UpdateCamera();
        }

        public void ExitPhotoMode()
        {
            if (!_isActive) return;
            _isActive = false;
            if (uiCanvasToHide != null) uiCanvasToHide.gameObject.SetActive(true);
            if (photoCamera != null && photoCamera != _mainCamera) photoCamera.gameObject.SetActive(false);
            if (_mainCamera != null) _mainCamera.gameObject.SetActive(true);
            ApplyFilter(PhotoFilter.None);
        }

        public void TogglePhotoMode()
        {
            if (_isActive) ExitPhotoMode(); else EnterPhotoMode();
        }

        private void Update()
        {
            if (!_isActive) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { ExitPhotoMode(); return; }
            if (Input.GetKeyDown(KeyCode.F)) { CycleFilter(); }

            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            _orbitAngle += horizontal * orbitSpeed * Time.unscaledDeltaTime;
            orbitHeight = Mathf.Clamp(orbitHeight + vertical * orbitSpeed * 0.5f * Time.unscaledDeltaTime, 0.5f, 8f);
            orbitDistance = Mathf.Clamp(orbitDistance - Input.mouseScrollDelta.y * zoomSpeed, 3f, 15f);

            if (Input.touchCount == 1)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began) { _touching = true; _lastTouchPos = touch.position; }
                else if (touch.phase == TouchPhase.Moved && _touching)
                {
                    _orbitAngle -= touch.deltaPosition.x * 0.3f;
                    orbitHeight = Mathf.Clamp(orbitHeight + touch.deltaPosition.y * 0.01f, 0.5f, 8f);
                }
                else if (touch.phase == TouchPhase.Ended) _touching = false;
            }
            else if (Input.touchCount == 2)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                float prev = (t0.position - t0.deltaPosition - (t1.position - t1.deltaPosition)).magnitude;
                float now = (t0.position - t1.position).magnitude;
                orbitDistance = Mathf.Clamp(orbitDistance - (now - prev) * 0.01f, 3f, 15f);
            }
            UpdateCamera();
        }

        private void UpdateCamera()
        {
            if (photoCamera == null || photoTarget == null) return;
            float radians = _orbitAngle * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Sin(radians) * orbitDistance, orbitHeight, Mathf.Cos(radians) * orbitDistance);
            photoCamera.transform.position = photoTarget.position + offset;
            photoCamera.transform.LookAt(photoTarget.position + Vector3.up * 1f);
        }

        public void CycleFilter()
        {
            int next = ((int)_currentFilter + 1) % Enum.GetValues(typeof(PhotoFilter)).Length;
            ApplyFilter((PhotoFilter)next);
        }

        public void ApplyFilter(PhotoFilter filter)
        {
            _currentFilter = filter;
            EnsureVolumeOverrides();
            if (_colorAdjustments == null) return;
            switch (filter)
            {
                case PhotoFilter.None:
                    _colorAdjustments.saturation.value = 0f; _colorAdjustments.contrast.value = 0f;
                    _colorAdjustments.colorFilter.value = Color.white; _colorAdjustments.postExposure.value = 0f;
                    _vignette.intensity.value = 0f; _bloom.intensity.value = 0f;
                    break;
                case PhotoFilter.GoldenHour:
                    _colorAdjustments.saturation.value = 25f; _colorAdjustments.contrast.value = 12f;
                    _colorAdjustments.colorFilter.value = new Color(1f, 0.9f, 0.75f); _colorAdjustments.postExposure.value = 0.25f;
                    _vignette.intensity.value = 0.25f; _bloom.intensity.value = 0.4f;
                    break;
                case PhotoFilter.BlossomPink:
                    _colorAdjustments.saturation.value = 35f; _colorAdjustments.contrast.value = 5f;
                    _colorAdjustments.colorFilter.value = new Color(1f, 0.85f, 0.9f); _colorAdjustments.postExposure.value = 0.15f;
                    _vignette.intensity.value = 0.3f; _bloom.intensity.value = 0.6f;
                    break;
                case PhotoFilter.NeonNight:
                    _colorAdjustments.saturation.value = 45f; _colorAdjustments.contrast.value = 25f;
                    _colorAdjustments.colorFilter.value = new Color(0.85f, 0.9f, 1f); _colorAdjustments.postExposure.value = -0.2f;
                    _vignette.intensity.value = 0.45f; _bloom.intensity.value = 1.0f;
                    break;
                case PhotoFilter.MonsoonCool:
                    _colorAdjustments.saturation.value = -10f; _colorAdjustments.contrast.value = 8f;
                    _colorAdjustments.colorFilter.value = new Color(0.85f, 0.95f, 1f); _colorAdjustments.postExposure.value = -0.1f;
                    _vignette.intensity.value = 0.2f; _bloom.intensity.value = 0.2f;
                    break;
                case PhotoFilter.Vintage:
                    _colorAdjustments.saturation.value = -25f; _colorAdjustments.contrast.value = 15f;
                    _colorAdjustments.colorFilter.value = new Color(1f, 0.92f, 0.78f); _colorAdjustments.postExposure.value = 0.1f;
                    _vignette.intensity.value = 0.4f; _bloom.intensity.value = 0.1f;
                    break;
            }
        }

        public void TakeScreenshot()
        {
            StartCoroutine(TakeScreenshotCoroutine());
        }

        private IEnumerator TakeScreenshotCoroutine()
        {
            bool wasActive = _isActive;
            if (uiCanvasToHide != null) uiCanvasToHide.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            string folder = Path.Combine(Application.persistentDataPath, "Screenshots");
            Directory.CreateDirectory(folder);
            string fileName = $"desi-drift-{DateTime.Now:yyyyMMdd-HHmmss}.png";
            string path = Path.Combine(folder, fileName);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForEndOfFrame();
            if (wasActive && uiCanvasToHide != null) uiCanvasToHide.gameObject.SetActive(false);
            Debug.Log($"[PhotoMode] Screenshot saved to {path}");
        }
    }
}
