using System.Collections;
using UnityEngine;
using DesiDrift.Services;
using DesiDrift.Core;

namespace DesiDrift.World
{
    public class ValleyAudioAmbience : MonoBehaviour
    {
        [Header("Ambience clips")]
        [SerializeField] private AudioClip birdsClip;
        [SerializeField] private AudioClip windClip;
        [SerializeField] private AudioClip templeBellClip;
        [SerializeField] private AudioClip riverClip;
        [SerializeField] private AudioClip musicCalmClip;

        [Header("Timing")]
        [SerializeField] private float birdIntervalMin = 6f;
        [SerializeField] private float birdIntervalMax = 18f;
        [SerializeField] private float bellIntervalMin = 25f;
        [SerializeField] private float bellIntervalMax = 60f;
        [SerializeField] private float windVolume = 0.25f;
        [SerializeField] private float riverVolume = 0.2f;

        private AudioSource _windSource;
        private AudioSource _riverSource;
        private IAudioService _audio;
        private Coroutine _birdLoop;
        private Coroutine _bellLoop;
        private ValleyEnvironment _environment;

        private void Awake()
        {
            _environment = FindObjectOfType<ValleyEnvironment>();
            _windSource = gameObject.AddComponent<AudioSource>();
            _riverSource = gameObject.AddComponent<AudioSource>();
            _windSource.loop = true; _windSource.volume = windVolume; _windSource.playOnAwake = false;
            _riverSource.loop = true; _riverSource.volume = riverVolume; _riverSource.playOnAwake = false;
        }

        private void Start()
        {
            _audio = ServiceLocator.TryGet<IAudioService>(out var a) ? a : null;
            if (windClip != null) { _windSource.clip = windClip; _windSource.Play(); }
            if (riverClip != null) { _riverSource.clip = riverClip; _riverSource.Play(); }
            if (musicCalmClip != null && _audio != null) _audio.PlayMusic(musicCalmClip, true);
            _birdLoop = StartCoroutine(BirdLoop());
            _bellLoop = StartCoroutine(BellLoop());
            if (_environment != null) _environment.OnPhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (_environment != null) _environment.OnPhaseChanged -= OnPhaseChanged;
        }

        private void OnPhaseChanged(ValleyTimeOfDay phase)
        {
            if (phase == ValleyTimeOfDay.Night)
            {
                _windSource.volume = windVolume * 0.6f;
                if (_birdLoop != null) StopCoroutine(_birdLoop);
            }
            else
            {
                _windSource.volume = windVolume;
                if (_birdLoop == null) _birdLoop = StartCoroutine(BirdLoop());
            }
            if (phase == ValleyTimeOfDay.Rain) _windSource.volume = windVolume * 1.4f;
        }

        private IEnumerator BirdLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(birdIntervalMin, birdIntervalMax));
                if (_audio != null && birdsClip != null && (_environment == null || _environment.CurrentPhase != ValleyTimeOfDay.Night))
                    _audio.PlaySFX(birdsClip, Random.Range(0.4f, 0.8f), Random.Range(0.9f, 1.15f));
            }
        }

        private IEnumerator BellLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(bellIntervalMin, bellIntervalMax));
                if (_audio != null && templeBellClip != null)
                    _audio.PlaySFX(templeBellClip, 0.55f, Random.Range(0.95f, 1.05f));
            }
        }

        public void SetWindVolume(float v) => _windSource.volume = v;
        public void SetRiverVolume(float v) => _riverSource.volume = v;
    }
}
