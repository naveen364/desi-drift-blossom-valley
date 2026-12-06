using System;
using UnityEngine;

namespace DesiDrift.Multiplayer
{
    /// <summary>
    /// Module 11 Phase 1 - replays a GhostData on a ghost car transform.
    /// Linear interpolation between 0.1s frames, so playback is smooth at any
    /// frame rate. The ghost has no physics and cannot collide with the player.
    /// </summary>
    public class GhostPlayer : MonoBehaviour
    {
        public GhostData Ghost { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; }
        public float PlaybackTime { get; private set; }
        public float TimeDifferenceVsPlayer { get; private set; }

        public event Action OnGhostFinished;

        private int _frameIndex;
        private Renderer[] _renderers;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            SetGhostVisible(false);
        }

        public void LoadGhost(GhostData ghost)
        {
            Ghost = ghost;
            PlaybackTime = 0f;
            _frameIndex = 0;
            IsFinished = false;
            IsPlaying = false;
            if (ghost != null && ghost.frames != null && ghost.frames.Count > 0)
            {
                var first = ghost.frames[0];
                transform.position = new Vector3(first.posX, first.posY, first.posZ);
                transform.rotation = Quaternion.Euler(0f, first.rotY, 0f);
            }
        }

        public void Play()
        {
            if (Ghost == null || Ghost.frames == null || Ghost.frames.Count < 2) return;
            IsPlaying = true;
            IsFinished = false;
            SetGhostVisible(true);
        }

        public void Pause() => IsPlaying = false;
        public void Resume() { if (!IsFinished) IsPlaying = true; }

        public void Stop()
        {
            IsPlaying = false;
            IsFinished = false;
            PlaybackTime = 0f;
            _frameIndex = 0;
            SetGhostVisible(false);
        }

        private void Update()
        {
            if (!IsPlaying || Ghost == null || Ghost.frames == null || Ghost.frames.Count < 2) return;
            PlaybackTime += Time.deltaTime;
            if (PlaybackTime >= Ghost.totalTime)
            {
                PlaybackTime = Ghost.totalTime;
                ApplyFrame(Ghost.frames[Ghost.frames.Count - 1]);
                IsPlaying = false;
                IsFinished = true;
                OnGhostFinished?.Invoke();
                return;
            }
            while (_frameIndex < Ghost.frames.Count - 2 && Ghost.frames[_frameIndex + 1].time <= PlaybackTime)
                _frameIndex++;
            var a = Ghost.frames[_frameIndex];
            var b = Ghost.frames[_frameIndex + 1];
            float span = Math.Max(0.0001f, b.time - a.time);
            float t = Mathf.Clamp01((PlaybackTime - a.time) / span);
            var pos = Vector3.Lerp(new Vector3(a.posX, a.posY, a.posZ), new Vector3(b.posX, b.posY, b.posZ), t);
            float rotY = Mathf.LerpAngle(a.rotY, b.rotY, t);
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        }

        private void ApplyFrame(GhostFrame frame)
        {
            transform.position = new Vector3(frame.posX, frame.posY, frame.posZ);
            transform.rotation = Quaternion.Euler(0f, frame.rotY, 0f);
        }

        public void UpdateTimeDifference(float playerTime)
        {
            TimeDifferenceVsPlayer = playerTime - PlaybackTime;
        }

        private void SetGhostVisible(bool visible)
        {
            foreach (var r in _renderers)
            {
                r.enabled = visible;
                if (!visible) continue;
                foreach (var mat in r.materials)
                {
                    if (mat == null) continue;
                    Color c = mat.color;
                    c.a = 0.55f;
                    mat.color = c;
                }
            }
            gameObject.SetActive(true);
        }
    }
}
