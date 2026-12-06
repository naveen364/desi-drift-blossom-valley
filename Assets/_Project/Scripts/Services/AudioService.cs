using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Services
{
    public interface IAudioService
    {
        void Initialize(float musicVol, float sfxVol, bool musicMuted, bool sfxMuted);
        void PlayMusic(AudioClip clip, bool loop = true);
        void PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f);
        void StopMusic();
        void SetMusicVolume(float v);
        void SetSFXVolume(float v);
        void SetMusicMuted(bool muted);
        void SetSFXMuted(bool muted);
    }

    public class AudioService : MonoBehaviour, IAudioService
    {
        private AudioSource _musicSource;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private const int SfxPoolSize = 8;
        private float _musicVolume = 0.8f;
        private float _sfxVolume = 0.9f;

        public void Initialize(float musicVol, float sfxVol, bool musicMuted, bool sfxMuted)
        {
            _musicVolume = musicVol; _sfxVolume = sfxVol;
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true; _musicSource.playOnAwake = false; _musicSource.volume = musicMuted ? 0f : _musicVolume;
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false; src.volume = sfxMuted ? 0f : _sfxVolume;
                _sfxPool.Add(src);
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || _musicSource == null) return;
            if (_musicSource.clip == clip && _musicSource.isPlaying) return;
            _musicSource.clip = clip; _musicSource.loop = loop; _musicSource.Play();
        }

        public void PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            foreach (var src in _sfxPool)
            {
                if (!src.isPlaying)
                {
                    src.clip = clip; src.volume = _sfxVolume * volume; src.pitch = pitch; src.Play();
                    return;
                }
            }
            var first = _sfxPool[0];
            first.clip = clip; first.volume = _sfxVolume * volume; first.pitch = pitch; first.Play();
        }

        public void StopMusic() { if (_musicSource != null) _musicSource.Stop(); }
        public void SetMusicVolume(float v) { _musicVolume = v; if (_musicSource != null) _musicSource.volume = v; }
        public void SetSFXVolume(float v) { _sfxVolume = v; foreach (var s in _sfxPool) s.volume = v; }
        public void SetMusicMuted(bool muted) { if (_musicSource != null) _musicSource.volume = muted ? 0f : _musicVolume; }
        public void SetSFXMuted(bool muted) { foreach (var s in _sfxPool) s.volume = muted ? 0f : _sfxVolume; }
    }
}
