using UnityEngine;

namespace DesiDrift.Audio
{
    /// <summary>
    /// Continuous engine sound driven by normalised RPM (0..1) and gear.
    /// Two looping sources: low engine loop + high turbo whine. Pitch and
    /// volume follow AnimationCurves so each car can feel different by
    /// swapping the curves and clips in the inspector.
    /// Attach to the player car (or any rival car) alongside an AudioSource pair
    /// created at runtime. No AudioService pool is used here because the
    /// engine sound must be a persistent loop with per-frame pitch control.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class EngineAudio : MonoBehaviour
    {
        [Header("Clips")]
        [SerializeField] private AudioClip engineLoopClip;
        [SerializeField] private AudioClip turboWhineClip;

        [Header("Pitch / Volume Curves (x = RPM 0..1)")]
        [SerializeField] private AnimationCurve pitchCurve = new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.4f, 0.9f),
            new Keyframe(0.8f, 1.35f), new Keyframe(1f, 1.7f));
        [SerializeField] private AnimationCurve volumeCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f), new Keyframe(0.5f, 0.7f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve whineVolumeCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.5f, 0.05f), new Keyframe(1f, 0.4f));

        [Header("Gear Shift")]
        [SerializeField] private AudioClip gearShiftClip;
        [SerializeField] private float gearShiftPitchDip = 0.75f;
        [SerializeField] private float gearShiftDipTime = 0.18f;
        [SerializeField] private float baseVolume = 0.85f;
        [SerializeField] private float smoothing = 8f;

        private AudioSource _engineSource;
        private AudioSource _whineSource;
        private AudioSource _shiftSource;
        private float _rpm;
        private float _targetRpm;
        private int _gear = 1;
        private float _dipTimer;
        private float _currentPitch = 0.55f;
        private bool _isRunning;

        public float Rpm => _rpm;
        public int Gear => _gear;
        public bool IsRunning => _isRunning;

        private void Awake()
        {
            _engineSource = GetComponent<AudioSource>();
            _engineSource.loop = true;
            _engineSource.playOnAwake = false;
            _engineSource.spatialBlend = 0.35f;
            _engineSource.minDistance = 4f;
            _engineSource.maxDistance = 60f;

            _whineSource = gameObject.AddComponent<AudioSource>();
            _whineSource.loop = true;
            _whineSource.playOnAwake = false;
            _whineSource.spatialBlend = 0.35f;
            _whineSource.minDistance = 4f;
            _whineSource.maxDistance = 45f;

            _shiftSource = gameObject.AddComponent<AudioSource>();
            _shiftSource.loop = false;
            _shiftSource.playOnAwake = false;
            _shiftSource.spatialBlend = 0.35f;
        }

        /// <summary>Call every FixedUpdate / Update from the car controller.</summary>
        public void SetEngineState(float normalisedRpm, int gear, bool throttleOn)
        {
            _targetRpm = Mathf.Clamp01(normalisedRpm);
            if (gear != _gear)
            {
                _gear = Mathf.Max(1, gear);
                OnGearShift();
            }
            if (!_isRunning && throttleOn) StartEngine();
        }

        public void StartEngine()
        {
            _isRunning = true;
            if (engineLoopClip != null && !_engineSource.isPlaying)
            {
                _engineSource.clip = engineLoopClip;
                _engineSource.Play();
            }
            if (turboWhineClip != null && !_whineSource.isPlaying)
            {
                _whineSource.clip = turboWhineClip;
                _whineSource.Play();
            }
        }

        public void StopEngine()
        {
            _isRunning = false;
            _engineSource.Stop();
            _whineSource.Stop();
        }

        private void OnGearShift()
        {
            _dipTimer = gearShiftDipTime;
            if (gearShiftClip != null)
            {
                _shiftSource.clip = gearShiftClip;
                _shiftSource.volume = 0.5f;
                _shiftSource.pitch = 1f;
                _shiftSource.Play();
            }
        }

        private void Update()
        {
            if (!_isRunning) return;
            _rpm = Mathf.MoveTowards(_rpm, _targetRpm, Time.deltaTime * smoothing * 0.25f);

            float pitch = pitchCurve.Evaluate(_rpm);
            if (_dipTimer > 0f)
            {
                _dipTimer -= Time.deltaTime;
                pitch *= gearShiftPitchDip;
            }
            _currentPitch = Mathf.Lerp(_currentPitch, pitch, Time.deltaTime * smoothing);
            _engineSource.pitch = _currentPitch;
            _engineSource.volume = volumeCurve.Evaluate(_rpm) * baseVolume;
            _whineSource.pitch = _currentPitch * 1.6f;
            _whineSource.volume = whineVolumeCurve.Evaluate(_rpm) * baseVolume;
        }

        /// <summary>Instant idle blip for menus / countdown. RPM snaps to idle.</summary>
        public void Rev(float amount)
        {
            _targetRpm = Mathf.Clamp01(amount);
            if (!_isRunning) StartEngine();
        }
    }
}
