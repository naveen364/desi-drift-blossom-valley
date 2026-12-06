using UnityEngine;

namespace DesiDrift.VFX
{
    /// <summary>
    /// Trauma-based camera shake. AddShake(amount) raises trauma (0..1);
    /// trauma decays over time and the camera offset is trauma squared,
    /// so small bumps stay subtle and crashes feel big. Apply to the race
    /// camera rig: this script offsets its own transform, so put it on a
    /// child "Shake" transform under the follow rig, not on the root camera.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float maxPositionOffset = 0.35f;
        [SerializeField] private float maxRotationOffset = 2.5f;
        [SerializeField] private float decayRate = 1.4f;
        [SerializeField] private float frequency = 28f;

        private float _trauma;
        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation;
        private float _time;

        public float Trauma => _trauma;

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _baseLocalRotation = transform.localRotation;
        }

        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + Mathf.Clamp01(amount));
        }

        public void AddCrashShake() => AddShake(0.85f);
        public void AddTakedownShake() => AddShake(0.7f);
        public void AddLandingShake(float impact) => AddShake(Mathf.Clamp01(impact) * 0.5f);
        public void AddNitroShake() => AddShake(0.18f);

        private void LateUpdate()
        {
            _time += Time.deltaTime * frequency;
            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - decayRate * Time.deltaTime);
                float shake = _trauma * _trauma;
                float x = (Mathf.PerlinNoise(_time, 0f) - 0.5f) * 2f;
                float y = (Mathf.PerlinNoise(0f, _time) - 0.5f) * 2f;
                float z = (Mathf.PerlinNoise(_time * 0.7f, _time * 0.7f) - 0.5f) * 2f;
                transform.localPosition = _baseLocalPosition + new Vector3(x, y, z) * maxPositionOffset * shake;
                transform.localRotation = _baseLocalRotation * Quaternion.Euler(
                    x * maxRotationOffset * shake,
                    y * maxRotationOffset * shake,
                    z * maxRotationOffset * shake * 0.5f);
            }
            else if (transform.localPosition != _baseLocalPosition)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
            }
        }

        public void StopShake()
        {
            _trauma = 0f;
            transform.localPosition = _baseLocalPosition;
            transform.localRotation = _baseLocalRotation;
        }
    }
}
