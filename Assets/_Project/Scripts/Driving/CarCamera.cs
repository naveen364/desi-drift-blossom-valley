using UnityEngine;

namespace DesiDrift.Driving
{
    [RequireComponent(typeof(Camera))]
    public class CarCamera : MonoBehaviour
    {
        [Header("Target")]
        public Transform target;
        public ArcadeCarController car;

        [Header("Follow")]
        public Vector3 followOffset = new Vector3(0f, 2.6f, -7.5f);
        public float followSmooth = 6f;
        public float lookAheadDistance = 8f;
        public float lookAheadSpeedFactor = 0.06f;

        [Header("FOV")]
        public float baseFov = 62f;
        public float nitroFovBonus = 16f;
        public float driftFovBonus = 6f;
        public float topSpeedFovBonus = 8f;
        public float fovSmooth = 4f;

        [Header("Shake")]
        public float shakeStrength = 0.35f;
        public float nitroShake = 0.6f;
        public float driftShake = 0.25f;
        public float shakeFrequency = 28f;

        private Camera _cam;
        private Vector3 _velocityRef;
        private float _shakeTime;
        private float _currentShake;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.fieldOfView = baseFov;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desiredPos = target.TransformPoint(followOffset);
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocityRef, 1f / followSmooth);
            Vector3 lookPoint = target.position + target.forward * (lookAheadDistance + (car != null ? car.SpeedMs * lookAheadSpeedFactor : 0f)) + Vector3.up * 1.2f;
            transform.LookAt(lookPoint);
            UpdateFov();
            UpdateShake();
        }

        private void UpdateFov()
        {
            if (_cam == null) return;
            float targetFov = baseFov;
            if (car != null)
            {
                targetFov += car.SpeedNormalized * topSpeedFovBonus;
                if (car.IsDrifting) targetFov += driftFovBonus;
            }
            var nitro = GetComponentInParent<Nitro.NitroSystem>();
            if (nitro == null && car != null) nitro = car.GetComponent<Nitro.NitroSystem>();
            if (nitro != null && nitro.IsBurning) targetFov += nitroFovBonus;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * fovSmooth);
        }

        private void UpdateShake()
        {
            float desiredShake = 0f;
            if (car != null)
            {
                desiredShake += car.SpeedNormalized * shakeStrength * 0.4f;
                if (car.IsDrifting) desiredShake += driftShake;
            }
            var nitro = car != null ? car.GetComponent<Nitro.NitroSystem>() : null;
            if (nitro != null && nitro.IsBurning) desiredShake += nitroShake;
            _currentShake = Mathf.Lerp(_currentShake, desiredShake, Time.deltaTime * 5f);
            if (_currentShake > 0.01f)
            {
                _shakeTime += Time.deltaTime * shakeFrequency;
                float x = (Mathf.PerlinNoise(_shakeTime, 0f) - 0.5f) * _currentShake * 0.12f;
                float y = (Mathf.PerlinNoise(0f, _shakeTime) - 0.5f) * _currentShake * 0.12f;
                transform.position += transform.right * x + transform.up * y;
            }
        }

        public void AddShakeImpulse(float strength)
        {
            _currentShake = Mathf.Max(_currentShake, strength);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = target.TransformPoint(followOffset);
            transform.LookAt(target.position + target.forward * lookAheadDistance + Vector3.up * 1.2f);
        }
    }
}
