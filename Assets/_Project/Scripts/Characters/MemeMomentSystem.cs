using System.Collections;
using TMPro;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: meme moments. On a big takedown or a hard crash the game
    /// freezes briefly, the camera pushes in (FOV kick), a bold caption pops
    /// up and a sound sting plays. Uses unscaled time so the freeze itself
    /// does not stall the coroutine, and always restores timeScale.
    /// </summary>
    public class MemeMomentSystem : MonoBehaviour
    {
        [Header("Caption UI")]
        [SerializeField] private GameObject captionPanel;
        [SerializeField] private TextMeshProUGUI captionText;
        [SerializeField] private TextMeshProUGUI captionSubText;

        [Header("Sting")]
        [SerializeField] private AudioClip takedownSting;
        [SerializeField] private AudioClip crashSting;
        [SerializeField] private AudioClip winSting;

        [Header("Timing")]
        [SerializeField] private float freezeTimeScale = 0.05f;
        [SerializeField] private float freezeDuration = 0.55f;
        [SerializeField] private float captionHoldDuration = 1.4f;
        [SerializeField] private float cooldownSeconds = 2.5f;
        [SerializeField] private float fovKick = 12f;

        private Camera _camera;
        private float _baseFov = 60f;
        private float _lastMomentTime = -100f;
        private bool _momentRunning;

        private static readonly string[] TakedownCaptions =
        {
            "TAKEDOWN!", "DHOL BAJA DIYA!", "SIDELINE MEIN BHEJ DIYA!", "FULL POWER!", "VALLEY KA RAJA!"
        };
        private static readonly string[] CrashCaptions =
        {
            "ARRE BAAP RE!", "CRASH HO GAYA!", "DRAMA SHURU!", "YEH KYA HO GAYA!"
        };

        private void Awake()
        {
            _camera = Camera.main;
            if (_camera != null) _baseFov = _camera.fieldOfView;
            if (captionPanel != null) captionPanel.SetActive(false);
        }

        public bool CanTrigger() => !_momentRunning && Time.unscaledTime - _lastMomentTime >= cooldownSeconds;

        public void PlayTakedown(string attackerName, string victimName)
        {
            if (!CanTrigger()) return;
            string caption = TakedownCaptions[Random.Range(0, TakedownCaptions.Length)];
            StartCoroutine(RunMoment(caption, $"{attackerName} ne {victimName} ko uda diya!", takedownSting));
        }

        public void PlayCrash(string characterName)
        {
            if (!CanTrigger()) return;
            string caption = CrashCaptions[Random.Range(0, CrashCaptions.Length)];
            StartCoroutine(RunMoment(caption, $"{characterName} ka crash!", crashSting));
        }

        public void PlayWin(string characterName)
        {
            if (!CanTrigger()) return;
            StartCoroutine(RunMoment("JEET GAYA!", $"{characterName} wins the valley!", winSting));
        }

        public void PlayCustom(string caption, string subCaption, AudioClip sting)
        {
            if (!CanTrigger()) return;
            StartCoroutine(RunMoment(caption, subCaption, sting));
        }

        private IEnumerator RunMoment(string caption, string subCaption, AudioClip sting)
        {
            _momentRunning = true;
            _lastMomentTime = Time.unscaledTime;
            float previousTimeScale = Time.timeScale;
            float previousFixedDelta = Time.fixedDeltaTime;

            if (ServiceLocator.TryGet<IAudioService>(out var audio) && sting != null) audio.PlaySFX(sting, 1f, 1f);

            if (captionText != null) captionText.text = caption;
            if (captionSubText != null) captionSubText.text = subCaption;
            if (captionPanel != null) captionPanel.SetActive(true);

            Time.timeScale = freezeTimeScale;
            Time.fixedDeltaTime = previousFixedDelta * freezeTimeScale;
            if (_camera != null) _camera.fieldOfView = _baseFov + fovKick;

            yield return new WaitForSecondsRealtime(freezeDuration);

            Time.timeScale = 1f;
            Time.fixedDeltaTime = previousFixedDelta;
            if (_camera != null) _camera.fieldOfView = _baseFov;

            yield return new WaitForSecondsRealtime(captionHoldDuration);
            if (captionPanel != null) captionPanel.SetActive(false);
            Time.timeScale = previousTimeScale;
            _momentRunning = false;
        }

        private void OnDisable()
        {
            if (_momentRunning)
            {
                Time.timeScale = 1f;
                if (_camera != null) _camera.fieldOfView = _baseFov;
                _momentRunning = false;
            }
        }
    }
}
