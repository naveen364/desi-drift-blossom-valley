using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Multiplayer
{
    [Serializable]
    public class GhostFrame
    {
        public float time;
        public float posX; public float posY; public float posZ;
        public float rotY;
        public float speedKmh;
        public bool nitroActive;
        public bool drifting;
    }

    [Serializable]
    public class GhostData
    {
        public string ghostId = "";
        public string playerName = "You";
        public string playerId = "";
        public string trackId = "";
        public string carId = "";
        public string characterId = "";
        public float totalTime;
        public float bestLapTime;
        public int totalLaps;
        public string recordedUtc = "";
        public int checksum;
        public List<GhostFrame> frames = new List<GhostFrame>();
    }

    /// <summary>
    /// Module 11 Phase 1 - records a ghost at 10 Hz (every 0.1s).
    /// Attach to the player car. Call StartRecording at race start and
    /// StopRecording at the finish line. No network is needed to record.
    /// </summary>
    public class GhostRecorder : MonoBehaviour
    {
        public const float RecordInterval = 0.1f;
        public bool IsRecording { get; private set; }
        public int FrameCount => _frames.Count;

        private readonly List<GhostFrame> _frames = new List<GhostFrame>();
        private float _elapsed;
        private float _timer;
        private string _trackId = "";
        private string _carId = "";
        private string _characterId = "";
        private string _playerId = "";
        private string _playerName = "You";

        public void Configure(string trackId, string carId, string characterId, string playerId, string playerName)
        {
            _trackId = trackId; _carId = carId; _characterId = characterId;
            _playerId = playerId; _playerName = playerName;
        }

        public void StartRecording()
        {
            _frames.Clear();
            _elapsed = 0f; _timer = 0f;
            IsRecording = true;
        }

        public GhostData StopRecording(float bestLapTime, int totalLaps)
        {
            IsRecording = false;
            var data = new GhostData
            {
                ghostId = Guid.NewGuid().ToString("N").Substring(0, 12),
                playerName = _playerName,
                playerId = _playerId,
                trackId = _trackId,
                carId = _carId,
                characterId = _characterId,
                totalTime = _elapsed,
                bestLapTime = bestLapTime,
                totalLaps = totalLaps,
                recordedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                frames = new List<GhostFrame>(_frames),
            };
            data.checksum = GhostChecksum.Compute(data);
            return data;
        }

        private void Update()
        {
            if (!IsRecording) return;
            _elapsed += Time.deltaTime;
            _timer += Time.deltaTime;
            if (_timer < RecordInterval) return;
            _timer = 0f;
            RecordFrame(_lastSpeed, _lastNitro, _lastDrift);
        }

        public void RecordFrame(float speedKmh = 0f, bool nitroActive = false, bool drifting = false)
        {
            var t = transform;
            _frames.Add(new GhostFrame
            {
                time = _elapsed,
                posX = t.position.x, posY = t.position.y, posZ = t.position.z,
                rotY = t.eulerAngles.y,
                speedKmh = speedKmh,
                nitroActive = nitroActive,
                drifting = drifting,
            });
        }

        // Called by the driving code each frame; the recorder samples at 0.1s.
        public void NotifySpeed(float speedKmh, bool nitroActive, bool drifting)
        {
            _lastSpeed = speedKmh; _lastNitro = nitroActive; _lastDrift = drifting;
        }

        private float _lastSpeed;
        private bool _lastNitro;
        private bool _lastDrift;

        private void LateUpdate()
        {
            // Keep the public Update path simple: frames use the latest notified speed.
            if (!IsRecording) return;
            if (_frames.Count > 0)
            {
                var last = _frames[_frames.Count - 1];
                last.speedKmh = _lastSpeed; last.nitroActive = _lastNitro; last.drifting = _lastDrift;
            }
        }
    }

    public static class GhostChecksum
    {
        public static int Compute(GhostData data)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + data.trackId.GetHashCode();
                hash = hash * 31 + data.frames.Count;
                hash = hash * 31 + ((int)(data.totalTime * 100));
                foreach (var f in data.frames)
                {
                    hash = hash * 31 + ((int)(f.posX * 100));
                    hash = hash * 31 + ((int)(f.posZ * 100));
                    hash = hash * 31 + ((int)f.time * 10);
                    if (hash % 997 == 0) break;
                }
                return hash;
            }
        }

        public static bool Verify(GhostData data)
        {
            if (data == null || data.frames == null || data.frames.Count == 0) return false;
            if (data.totalTime <= 0f) return false;
            return Compute(data) == data.checksum;
        }
    }
}
