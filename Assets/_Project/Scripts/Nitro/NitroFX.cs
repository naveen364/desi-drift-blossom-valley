using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Nitro
{
    public class NitroFX : MonoBehaviour
    {
        [Header("Wiring")]
        public NitroSystem nitro;
        public Driving.ArcadeCarController car;
        public Volume postVolume;

        [Header("Exhaust Flames")]
        public ParticleSystem blueFlames;
        public ParticleSystem orangeFlames;
        public Transform leftExhaust;
        public Transform rightExhaust;
        public AudioClip nitroRoarClip;

        [Header("Speed Lines")]
        public ParticleSystem speedLines;
        public RectTransform speedLinesOverlay;

        [Header("Post - Radial Blur Approximation")]
        public float maxVignette = 0.45f;
        public float maxChromatic = 0.6f;
        public float fxSmooth = 5f;

        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private AudioSource _roarSource;
        private float _fxAmount;

        private void Awake()
        {
            if (nitro == null) nitro = GetComponent<NitroSystem>();
            if (car == null) car = GetComponent<Driving.ArcadeCarController>();
            if (postVolume != null && postVolume.profile != null)
            {
                postVolume.profile.TryGet(out _vignette);
                postVolume.profile.TryGet(out _chromatic);
            }
            _roarSource = gameObject.AddComponent<AudioSource>();
            _roarSource.loop = true;
            _roarSource.playOnAwake = false;
            _roarSource.clip = nitroRoarClip;
            _roarSource.volume = 0f;
            if (nitro != null)
            {
                nitro.OnBurnStarted += HandleBurnStarted;
                nitro.OnBurnEnded += HandleBurnEnded;
            }
            EventBus.Subscribe<PerfectBurnEvent>(HandlePerfectBurn);
            EventBus.Subscribe<DhamakaEvent>(HandleDhamaka);
        }

        private void OnDestroy()
        {
            if (nitro != null)
            {
                nitro.OnBurnStarted -= HandleBurnStarted;
                nitro.OnBurnEnded -= HandleBurnEnded;
            }
            EventBus.Unsubscribe<PerfectBurnEvent>(HandlePerfectBurn);
            EventBus.Unsubscribe<DhamakaEvent>(HandleDhamaka);
        }

        private void Update()
        {
            float target = 0f;
            if (nitro != null && nitro.IsBurning) target = 1f;
            else if (nitro != null && nitro.IsPerfectBurnActive) target = 1f;
            var dhamaka = GetComponent<DhamakaBurst>();
            if (dhamaka != null && dhamaka.IsActive) target = 1f;
            _fxAmount = Mathf.Lerp(_fxAmount, target, Time.deltaTime * fxSmooth);

            if (_vignette != null) _vignette.intensity.value = _fxAmount * maxVignette;
            if (_chromatic != null) _chromatic.intensity.value = _fxAmount * maxChromatic;

            if (_roarSource != null && nitroRoarClip != null)
            {
                float speedPitch = car != null ? 0.9f + car.SpeedNormalized * 0.5f : 1f;
                _roarSource.pitch = Mathf.Lerp(_roarSource.pitch, speedPitch, Time.deltaTime * 3f);
                float targetVol = _fxAmount * 0.55f;
                if (!_roarSource.isPlaying && targetVol > 0.02f) _roarSource.Play();
                _roarSource.volume = targetVol;
                if (targetVol <= 0.02f && _roarSource.isPlaying) _roarSource.Stop();
            }

            bool flamesOn = _fxAmount > 0.15f;
            SetParticles(blueFlames, flamesOn && nitro != null && !nitro.IsPerfectBurnActive);
            SetParticles(orangeFlames, flamesOn && nitro != null && nitro.IsPerfectBurnActive);
            SetParticles(speedLines, _fxAmount > 0.4f);
            if (speedLinesOverlay != null) speedLinesOverlay.gameObject.SetActive(_fxAmount > 0.4f);
        }

        private void SetParticles(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isPlaying) ps.Play();
            if (!on && ps.isPlaying) ps.Stop();
        }

        private void HandleBurnStarted()
        {
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && nitroRoarClip != null)
            {
            }
        }

        private void HandleBurnEnded() { }

        private void HandlePerfectBurn(PerfectBurnEvent e)
        {
            if (!e.Success) return;
            if (orangeFlames != null) orangeFlames.Play();
        }

        private void HandleDhamaka(DhamakaEvent e)
        {
            if (!e.Started) return;
            if (orangeFlames != null) orangeFlames.Play();
            if (blueFlames != null) blueFlames.Play();
        }
    }
}
