using System.Collections;
using TMPro;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: catchphrase and race voice lines. Audio goes through
    /// AudioService (Module 1) so volume/mute settings apply; subtitles are
    /// shown on a TextMeshPro label for the length of the clip, or a fixed
    /// 2.5 seconds when no clip is assigned yet.
    /// </summary>
    public class VoiceLineSystem : MonoBehaviour
    {
        [Header("Subtitles")]
        [SerializeField] private GameObject subtitlePanel;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private float defaultSubtitleDuration = 2.5f;

        private Coroutine _subtitleCoroutine;

        private void Awake()
        {
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
        }

        public void PlayCatchphrase(CharacterData character)
        {
            if (character == null) return;
            PlayLine(character.voiceLine, character.catchphrase, character.displayName);
        }

        public void PlayCatchphraseById(CharacterDatabase database, string characterId)
        {
            if (database == null) return;
            PlayCatchphrase(database.GetById(characterId));
        }

        public void PlayLine(AudioClip clip, string subtitle, string speakerName = "")
        {
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && clip != null)
                audio.PlaySFX(clip, 1f, 1f);
            float duration = clip != null ? Mathf.Max(clip.length, 0.5f) : defaultSubtitleDuration;
            ShowSubtitle(subtitle, speakerName, duration);
        }

        public void PlayLineWithText(AudioClip clip, string subtitle, float durationSeconds)
        {
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && clip != null)
                audio.PlaySFX(clip, 1f, 1f);
            ShowSubtitle(subtitle, "", durationSeconds);
        }

        public void HideSubtitle()
        {
            if (_subtitleCoroutine != null) StopCoroutine(_subtitleCoroutine);
            _subtitleCoroutine = null;
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
        }

        private void ShowSubtitle(string subtitle, string speakerName, float duration)
        {
            if (subtitlePanel == null || subtitleText == null) return;
            subtitleText.text = string.IsNullOrEmpty(speakerName) ? subtitle : $"{speakerName}: {subtitle}";
            subtitlePanel.SetActive(true);
            if (_subtitleCoroutine != null) StopCoroutine(_subtitleCoroutine);
            _subtitleCoroutine = StartCoroutine(HideSubtitleAfter(duration));
        }

        private IEnumerator HideSubtitleAfter(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
            _subtitleCoroutine = null;
        }
    }
}
