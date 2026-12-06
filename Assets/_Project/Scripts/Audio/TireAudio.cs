using UnityEngine;

namespace DesiDrift.Audio
{
    /// <summary>
    /// Looping tyre screech. Feed wheel slip (0..1, from the car controller:
    /// lateral slip while drifting, or longitudinal slip on launch) and the
    /// screech volume follows a curve. Two sources allow front/rear to be
    /// panned slightly apart when two instances are used.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class TireAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip screechClip;
        [SerializeField] private AnimationCurve volumeBySlip = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.25f, 0.15f),
            new Keyframe(0.55f, 0.6f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve pitchBySlip = new AnimationCurve(
            new Keyframe(0f, 0.85f), new Keyframe(1f, 1.25f));
        [SerializeField] private float smoothing = 10f;
        [SerializeField] private float maxVolume = 0.8f;

        private AudioSource _source;
        private float _slip;
        private float _displaySlip;

        public float Slip => _slip;
        public bool IsScreeching => _displaySlip > 0.2f;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0.4f;
            _source.minDistance = 3f;
            _source.maxDistance = 40f;
            if (screechClip != null) _source.clip = screechClip;
        }

        /// <summary>Call every frame. slip 0 = grip, 1 = full slide.</summary>
        public void SetSlip(float slip)
        {
            _slip = Mathf.Clamp01(slip);
        }

        private void Update()
        {
            _displaySlip = Mathf.Lerp(_displaySlip, _slip, Time.deltaTime * smoothing);
            if (_source.clip == null) return;

            if (_displaySlip > 0.05f)
            {
                if (!_source.isPlaying) _source.Play();
                _source.volume = volumeBySlip.Evaluate(_displaySlip) * maxVolume;
                _source.pitch = pitchBySlip.Evaluate(_displaySlip);
            }
            else if (_source.isPlaying)
            {
                _source.volume = Mathf.Lerp(_source.volume, 0f, Time.deltaTime * smoothing);
                if (_source.volume < 0.01f) _source.Stop();
            }
        }

        public void StopScreech()
        {
            _slip = 0f;
            _displaySlip = 0f;
            if (_source.isPlaying) _source.Stop();
        }
    }
}
