using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Driving
{
    [RequireComponent(typeof(Rigidbody))]
    public class ArcadeCarController : MonoBehaviour
    {
        [Header("Car Data")]
        public CarData carData;
        public CarRuntimeStats Stats = new CarRuntimeStats();

        [Header("Wheels - Raycast Suspension")]
        public Transform[] wheelPoints = new Transform[4];
        public LayerMask groundMask = ~0;
        public float suspensionRestLength = 0.45f;
        public float wheelRadius = 0.34f;

        [Header("Tuning")]
        public float steerSmoothing = 8f;
        public float airControl = 0.35f;
        public float driftMinSpeedKmh = 55f;
        public float driftSteerBoost = 1.45f;
        public float stabilityAssist = 2.5f;

        [Header("State - Read Only")]
        public float SpeedKmh { get; private set; }
        public float SpeedMs { get; private set; }
        public float SpeedNormalized { get; private set; }
        public float SteeringInput { get; private set; }
        public float ThrottleInput { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsAirborne => !IsGrounded;
        public int GroundedWheelCount { get; private set; }
        public bool IsDrifting { get; private set; }
        public float DriftAngleDeg { get; private set; }
        public float AirTime { get; private set; }
        public float NitroBoostMultiplier { get; set; } = 1f;
        public Vector3 LocalVelocity { get; private set; }

        public event System.Action OnBecameAirborne;
        public event System.Action<float> OnLanded;
        public event System.Action<bool> OnDriftStateChanged;

        private Rigidbody _rb;
        private IInputService _input;
        private bool _wasGrounded = true;
        private float _currentSteer;
        private float _airTimer;
        private bool[] _wheelGrounded = new bool[4];
        private float[] _suspensionCompression = new float[4];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1200f;
            _rb.drag = 0.12f;
            _rb.angularDrag = 1.2f;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0.1f);
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (ServiceLocator.TryGet<IInputService>(out var input)) _input = input;
        }

        public void ApplyCar(CarData car, CarProgress progress = null)
        {
            carData = car;
            Stats = CarStatsResolver.FromCarData(car, progress);
            suspensionRestLength = Stats.SuspensionRestLength;
            wheelRadius = Stats.WheelRadius;
        }

        private void FixedUpdate()
        {
            ReadInput();
            UpdateSuspension();
            UpdateDriveAndSteering();
            UpdateGripAndStability();
            UpdateSpeedState();
            UpdateAirborneState();
        }

        private void ReadInput()
        {
            if (_input == null)
            {
                SteeringInput = Input.GetAxis("Horizontal");
                ThrottleInput = Input.GetKey(KeyCode.S) ? 0f : 1f;
                return;
            }
            SteeringInput = _input.Steering;
            if (_input.AutoDriveAssist) ThrottleInput = _input.IsBrakeHeld ? 0f : 1f;
            else ThrottleInput = _input.Throttle;
        }

        private void UpdateSuspension()
        {
            GroundedWheelCount = 0;
            for (int i = 0; i < 4; i++)
            {
                if (wheelPoints == null || wheelPoints.Length <= i || wheelPoints[i] == null) continue;
                Transform wp = wheelPoints[i];
                float rayLen = suspensionRestLength + wheelRadius;
                bool hit = Physics.Raycast(wp.position, -transform.up, out RaycastHit rh, rayLen, groundMask, QueryTriggerInteraction.Ignore);
                _wheelGrounded[i] = hit;
                if (!hit) { _suspensionCompression[i] = 0f; continue; }
                GroundedWheelCount++;
                float compression = 1f - (rh.distance - wheelRadius) / suspensionRestLength;
                compression = Mathf.Clamp01(compression);
                _suspensionCompression[i] = compression;
                float springForce = compression * Stats.SuspensionStiffness;
                Vector3 wheelVel = _rb.GetPointVelocity(wp.position);
                float verticalVel = Vector3.Dot(wheelVel, transform.up);
                float damperForce = -verticalVel * Stats.SuspensionDamping;
                float total = springForce + damperForce;
                _rb.AddForceAtPosition(transform.up * total, wp.position, ForceMode.Force);
                if (rh.collider != null && rh.collider.attachedRigidbody != null)
                    rh.collider.attachedRigidbody.AddForceAtPosition(-transform.up * total * 0.25f, rh.point, ForceMode.Force);
            }
            IsGrounded = GroundedWheelCount >= 2;
        }

        private void UpdateDriveAndSteering()
        {
            LocalVelocity = transform.InverseTransformDirection(_rb.velocity);
            float forwardSpeed = LocalVelocity.z;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Stats.TopSpeedMs);
            float steerTarget = SteeringInput * Stats.MaxSteerAngle * (1f - speedFactor * 0.55f);
            if (IsDrifting) steerTarget *= driftSteerBoost;
            _currentSteer = Mathf.Lerp(_currentSteer, steerTarget, Time.fixedDeltaTime * Stats.SteeringSpeed * steerSmoothing * 0.5f);

            if (IsGrounded)
            {
                float effectiveTopSpeed = Stats.TopSpeedMs * NitroBoostMultiplier;
                if (forwardSpeed < effectiveTopSpeed && ThrottleInput > 0.01f)
                {
                    float accel = Stats.Acceleration * ThrottleInput * NitroBoostMultiplier;
                    accel *= 1f - speedFactor * 0.45f;
                    _rb.AddForce(transform.forward * accel * _rb.mass * 0.01f, ForceMode.Force);
                }
                if (ThrottleInput <= 0.01f)
                {
                    _rb.AddForce(-transform.forward * forwardSpeed * 1.4f * _rb.mass * 0.01f, ForceMode.Force);
                }
                float steerRad = _currentSteer * Mathf.Deg2Rad;
                float yawRate = steerRad * forwardSpeed * 0.055f * (Stats.Handling / 5f);
                if (IsDrifting) yawRate *= 1.35f;
                _rb.AddTorque(transform.up * yawRate * _rb.mass * 0.02f, ForceMode.Force);
                _rb.AddForce(-transform.up * Stats.Downforce * speedFactor * _rb.mass * 0.01f, ForceMode.Force);
            }
            else
            {
                _rb.AddTorque(transform.up * SteeringInput * airControl * _rb.mass * 0.01f, ForceMode.Force);
            }
        }

        private void UpdateGripAndStability()
        {
            if (!IsGrounded) return;
            Vector3 vel = _rb.velocity;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            float forwardSpeed = Vector3.Dot(vel, forward);
            float lateralSpeed = Vector3.Dot(vel, right);
            float grip = IsDrifting ? Stats.DriftGrip : Stats.Grip;
            float lateralDamp = Mathf.Clamp01(grip * Time.fixedDeltaTime);
            Vector3 newVel = forward * forwardSpeed + right * lateralSpeed * (1f - lateralDamp);
            newVel.y = vel.y;
            _rb.velocity = newVel;

            bool wantDrift = _input != null ? _input.IsDriftHeld : Input.GetKey(KeyCode.Space);
            bool canDrift = Mathf.Abs(SpeedKmh) > driftMinSpeedKmh && Mathf.Abs(SteeringInput) > 0.25f && IsGrounded;
            bool newDrift = wantDrift && canDrift;
            if (newDrift != IsDrifting)
            {
                IsDrifting = newDrift;
                OnDriftStateChanged?.Invoke(IsDrifting);
            }
            DriftAngleDeg = IsDrifting ? Vector3.SignedAngle(transform.forward, vel.normalized, Vector3.up) : 0f;

            if (!IsDrifting && Mathf.Abs(forwardSpeed) > 8f)
            {
                Quaternion targetUp = Quaternion.FromToRotation(transform.up, Vector3.up) * transform.rotation;
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetUp, Time.fixedDeltaTime * stabilityAssist * 0.35f));
                float roll = transform.eulerAngles.z;
                if (roll > 180f) roll -= 360f;
                _rb.AddTorque(-transform.forward * roll * 0.02f * _rb.mass, ForceMode.Force);
            }
        }

        private void UpdateSpeedState()
        {
            SpeedMs = _rb.velocity.magnitude;
            SpeedKmh = SpeedMs * 3.6f;
            SpeedNormalized = Mathf.Clamp01(SpeedMs / (Stats.TopSpeedMs * 1.35f));
        }

        private void UpdateAirborneState()
        {
            if (IsGrounded)
            {
                if (!_wasGrounded)
                {
                    OnLanded?.Invoke(_airTimer);
                    _airTimer = 0f;
                }
                AirTime = 0f;
            }
            else
            {
                _airTimer += Time.fixedDeltaTime;
                AirTime = _airTimer;
                if (_wasGrounded) OnBecameAirborne?.Invoke();
            }
            _wasGrounded = IsGrounded;
        }

        public void AddImpulse(Vector3 impulse) => _rb.AddForce(impulse, ForceMode.Impulse);
        public void AddSpeedBoost(float extraMs, float durationSeconds) => StartCoroutine(SpeedBoostRoutine(extraMs, durationSeconds));
        private System.Collections.IEnumerator SpeedBoostRoutine(float extraMs, float durationSeconds)
        {
            float old = NitroBoostMultiplier;
            NitroBoostMultiplier = Mathf.Max(old, 1f + extraMs / Mathf.Max(Stats.TopSpeedMs, 1f));
            yield return new WaitForSeconds(durationSeconds);
            NitroBoostMultiplier = old;
        }

        public void ResetToTrack(Vector3 position, Quaternion rotation)
        {
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(position, rotation);
            IsDrifting = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (wheelPoints == null) return;
            Gizmos.color = Color.yellow;
            foreach (var wp in wheelPoints)
            {
                if (wp == null) continue;
                Gizmos.DrawLine(wp.position, wp.position - transform.up * (suspensionRestLength + wheelRadius));
                Gizmos.DrawWireSphere(wp.position - transform.up * suspensionRestLength, wheelRadius);
            }
        }
    }
}
