using UnityEngine;

namespace DesiDrift.Racing
{
    [RequireComponent(typeof(Rigidbody))]
    public class AIRivalController : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string rivalName = "Rival";
        [SerializeField] private int participantId;

        [Header("Car")]
        [SerializeField] private float baseTopSpeedKmh = 170f;
        [SerializeField] private float baseAcceleration = 18f;
        [SerializeField] private float steeringSpeed = 2.2f;
        [SerializeField] private float lookAheadMetres = 28f;
        [SerializeField] private float lateralOffset = 0f;

        [Header("Behaviour")]
        [SerializeField] private float takedownCooldown = 8f;
        [SerializeField] private float takedownRange = 9f;
        [SerializeField] private float mistakeRecoverySeconds = 1.2f;

        public string RivalName => rivalName;
        public int ParticipantId => participantId;
        public float CurrentSpeedKmh { get; private set; }
        public bool IsEliminated { get; private set; }
        public bool IsWrecked { get; private set; }

        private SplineTrack _track;
        private RaceTypeRules _rules;
        private AIDifficultySettings _difficulty;
        private Rigidbody _rb;
        private Transform _playerTransform;
        private float _distanceAlongTrack;
        private float _takedownTimer;
        private float _mistakeTimer;
        private float _nitroTimer;
        private float _targetSpeedKmh;
        private bool _hasContext;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _playerTransform = player.transform;
        }

        public void SetRaceContext(SplineTrack track, RaceTypeRules rules, AIDifficultySettings difficulty)
        {
            _track = track;
            _rules = rules;
            _difficulty = difficulty;
            _hasContext = true;
            lateralOffset = Random.Range(-3f, 3f);
            _targetSpeedKmh = baseTopSpeedKmh * difficulty.topSpeedFactor;
        }

        public void SetParticipantId(int id) => participantId = id;
        public void SetRivalName(string name) => rivalName = name;
        public void SetPlayerTransform(Transform player) => _playerTransform = player;

        private void FixedUpdate()
        {
            if (!_hasContext || _track == null || IsEliminated) return;
            if (IsWrecked)
            {
                _rb.velocity *= 0.92f;
                return;
            }
            _takedownTimer -= Time.fixedDeltaTime;
            if (_mistakeTimer > 0f) { _mistakeTimer -= Time.fixedDeltaTime; _rb.velocity *= 0.98f; return; }
            if (Random.value < _difficulty.mistakeChance * Time.fixedDeltaTime) _mistakeTimer = mistakeRecoverySeconds;

            _distanceAlongTrack = _track.GetClosestDistance(transform.position);
            float targetDistance = _distanceAlongTrack + lookAheadMetres;
            Vector3 targetPoint = _track.GetPointAtDistance(targetDistance);
            Vector3 tangent = _track.GetTangentAtDistance(targetDistance);
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            targetPoint += right * lateralOffset;

            float rubberBand = RubberBandSpeed();
            float desiredKmh = _targetSpeedKmh + rubberBand;
            if (_nitroTimer > 0f) { desiredKmh *= 1.25f; _nitroTimer -= Time.fixedDeltaTime; }
            else if (Random.value < _difficulty.nitroUseChance * Time.fixedDeltaTime && _track.GetLateralOffset(transform.position) < 3f) _nitroTimer = 2f;

            Vector3 toTarget = targetPoint - transform.position;
            toTarget.y = 0f;
            float steerAngle = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(steerAngle / 30f, -1f, 1f) * _difficulty.corneringFactor;
            transform.Rotate(0f, steer * steeringSpeed * 60f * Time.fixedDeltaTime, 0f);

            float currentKmh = _rb.velocity.magnitude * 3.6f;
            CurrentSpeedKmh = currentKmh;
            float accel = baseAcceleration * _difficulty.accelerationFactor;
            if (currentKmh < desiredKmh)
                _rb.AddForce(transform.forward * accel * _rb.mass * Time.fixedDeltaTime, ForceMode.Impulse);
            else if (currentKmh > desiredKmh * 1.05f)
                _rb.velocity *= 0.985f;

            TryTakedown();
            KeepOnTrack();
        }

        private float RubberBandSpeed()
        {
            if (_playerTransform == null || _track == null) return 0f;
            float playerDist = _track.GetClosestDistance(_playerTransform.position);
            float gap = playerDist - _distanceAlongTrack;
            if (Mathf.Abs(gap) > _difficulty.rubberBandMaxDistance) gap = Mathf.Sign(gap) * _difficulty.rubberBandMaxDistance;
            float behind = gap > 0f ? 1f : -1f;
            return behind * _difficulty.rubberBandStrength * 18f * Mathf.Clamp01(Mathf.Abs(gap) / 100f);
        }

        private void TryTakedown()
        {
            if (_playerTransform == null || _takedownTimer > 0f) return;
            float dist = Vector3.Distance(transform.position, _playerTransform.position);
            if (dist > takedownRange) return;
            if (Random.value > _difficulty.aggression) return;
            _takedownTimer = takedownCooldown;
            Vector3 dir = (_playerTransform.position - transform.position).normalized;
            float side = Vector3.Dot(transform.right, dir);
            transform.Rotate(0f, Mathf.Sign(side) * 12f, 0f);
            Debug.Log($"[AI] {rivalName} attempted a takedown on the player (aggression {_difficulty.aggression:F2})");
        }

        private void KeepOnTrack()
        {
            float lateral = _track.GetLateralOffset(transform.position);
            float half = _track.TrackWidth * 0.5f;
            if (Mathf.Abs(lateral) > half + 1f)
            {
                Vector3 centre = _track.GetPointAtDistance(_distanceAlongTrack);
                Vector3 dir = (centre - transform.position).normalized;
                _rb.AddForce(dir * 8f * _rb.mass * Time.fixedDeltaTime, ForceMode.Impulse);
            }
        }

        public void Wreck(float wreckSeconds = 3f)
        {
            if (IsWrecked) return;
            IsWrecked = true;
            _rb.velocity *= 0.25f;
            Invoke(nameof(RecoverFromWreck), wreckSeconds);
        }

        private void RecoverFromWreck()
        {
            IsWrecked = false;
            lateralOffset = Random.Range(-3f, 3f);
        }

        public void Eliminate()
        {
            IsEliminated = true;
            _rb.velocity = Vector3.zero;
            gameObject.SetActive(false);
        }

        public float DistanceAlongTrack => _distanceAlongTrack;
    }
}
