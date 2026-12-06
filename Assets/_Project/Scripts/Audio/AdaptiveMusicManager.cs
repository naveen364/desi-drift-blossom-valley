using System.Collections;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Audio
{
    /// <summary>
    /// Adaptive music. Hub = calm track. Race = base track plus two extra
    /// layers (drums, lead) whose volume follows race intensity (speed,
    /// position, nitro, close rivals). Switching tracks crossfades over
    /// a configurable time instead of cutting. Layers are separate looping
    /// AudioSources started in sync, so intensity can rise and fall smoothly.
    /// Music goes through AudioService volume settings via the mixer's
    /// per-source volume multiplier stored here.
    /// </summary>
    public class AdaptiveMusicManager : MonoBehaviour
    {
        public enum MusicContext { Hub, Race, Results, Menu }

        [Header("Tracks")]
        [SerializeField] private AudioClip hubMusicClip;
        [SerializeField] private AudioClip raceMusicClip;
        [SerializeField] private AudioClip raceDrumsLayerClip;
        [SerializeField] private AudioClip raceLeadLayerClip;
        [SerializeField] private AudioClip resultsMusicClip;
        [SerializeField] private AudioClip menuMusicClip;

        [Header("Mix")]
        [SerializeField] private float crossfadeDuration = 1.5f;
        [SerializeField] private float baseMusicVolume = 0.55f;
        [SerializeField] private float drumsMaxVolume = 0.5f;
        [SerializeField] private float leadMaxVolume = 0.45f;
        [SerializeField] private float layerFadeSpeed = 2f;

        private AudioSource _mainSource;
        private AudioSource _drumsSource;
        private AudioSource _leadSource;
        private AudioSource _fadeSource;
        private MusicContext _context = MusicContext.Menu;
        private float _intensity;
        private float _targetIntensity;
        private Coroutine _crossfadeRoutine;

        public MusicContext Context => _context;
        public float Intensity => _intensity;

        private void Awake()
        {
            _mainSource = CreateSource("MusicMain");
            _drumsSource = CreateSource("MusicDrums");
            _leadSource = CreateSource("MusicLead");
            _fadeSource = CreateSource("MusicFade");
        }

        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private float MusicVolumeMultiplier()
        {
            if (ServiceLocator.TryGet<ISaveService>(out var save))
                return save.Data.musicMuted ? 0f : save.Data.musicVolume;
            return 1f;
        }

        /// <summary>Call every frame from the race controller: 0 = cruising, 1 = final lap, nitro, P1 battle.</summary>
        public void SetRaceIntensity(float intensity, int racePosition, int totalRacers)
        {
            float positionFactor = totalRacers > 1 ? 1f - ((float)(racePosition - 1) / (totalRacers - 1)) * 0.5f : 0.5f;
            _targetIntensity = Mathf.Clamp01(intensity * 0.7f + positionFactor * 0.3f);
        }

        public void SetContext(MusicContext context)
        {
            if (context == _context && _mainSource.isPlaying) return;
            _context = context;
            AudioClip clip = context switch
            {
                MusicContext.Hub => hubMusicClip,
                MusicContext.Race => raceMusicClip,
                MusicContext.Results => resultsMusicClip,
                _ => menuMusicClip,
            };
            if (clip == null) return;
            if (_crossfadeRoutine != null) StopCoroutine(_crossfadeRoutine);
            _crossfadeRoutine = StartCoroutine(CrossfadeTo(clip));
            bool isRace = context == MusicContext.Race;
            if (isRace)
            {
                StartLayer(_drumsSource, raceDrumsLayerClip);
                StartLayer(_leadSource, raceLeadLayerClip);
            }
            else
            {
                StopLayer(_drumsSource);
                StopLayer(_leadSource);
            }
        }

        private void StartLayer(AudioSource source, AudioClip clip)
        {
            if (clip == null) return;
            source.clip = clip;
            if (!source.isPlaying) source.Play();
        }

        private void StopLayer(AudioSource source)
        {
            source.volume = 0f;
            source.Stop();
        }

        private IEnumerator CrossfadeTo(AudioClip newClip)
        {
            _fadeSource.clip = _mainSource.clip;
            if (_mainSource.isPlaying)
            {
                _fadeSource.volume = _mainSource.volume;
                _fadeSource.timeSamples = _mainSource.timeSamples;
                _fadeSource.Play();
            }
            _mainSource.clip = newClip;
            _mainSource.volume = 0f;
            _mainSource.Play();

            float elapsed = 0f;
            float mult = MusicVolumeMultiplier();
            while (elapsed < crossfadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / crossfadeDuration);
                _mainSource.volume = baseMusicVolume * mult * t;
                _fadeSource.volume = baseMusicVolume * mult * (1f - t);
                yield return null;
            }
            _fadeSource.Stop();
            _mainSource.volume = baseMusicVolume * mult;
            _crossfadeRoutine = null;
        }

        private void Update()
        {
            _intensity = Mathf.Lerp(_intensity, _targetIntensity, Time.deltaTime * layerFadeSpeed);
            float mult = MusicVolumeMultiplier();
            if (_context == MusicContext.Race)
            {
                _drumsSource.volume = Mathf.Lerp(_drumsSource.volume, drumsMaxVolume * mult * Mathf.Clamp01(_intensity * 1.6f), Time.deltaTime * layerFadeSpeed);
                _leadSource.volume = Mathf.Lerp(_leadSource.volume, leadMaxVolume * mult * Mathf.Clamp01((_intensity - 0.45f) * 1.8f), Time.deltaTime * layerFadeSpeed);
            }
        }

        public void StopAllMusic()
        {
            _mainSource.Stop();
            _fadeSource.Stop();
            StopLayer(_drumsSource);
            StopLayer(_leadSource);
        }
    }
}
