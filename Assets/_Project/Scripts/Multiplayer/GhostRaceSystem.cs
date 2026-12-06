using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Multiplayer
{
    public interface ICloudGhostProvider
    {
        Task<bool> UploadGhostAsync(GhostData ghost);
        Task<GhostData> DownloadGhostAsync(string ghostId);
        Task<List<GhostData>> DownloadTopGhostsAsync(string trackId, int count);
    }

    /// <summary>
    /// Local ghost provider: stores ghosts on device and simulates the cloud
    /// with the same interface. Swap it for a real backend later without
    /// changing any caller. No server is required.
    /// </summary>
    public class LocalGhostProvider : ICloudGhostProvider
    {
        private string GhostDir => Path.Combine(Application.persistentDataPath, "ghosts");

        public Task<bool> UploadGhostAsync(GhostData ghost)
        {
            try
            {
                Directory.CreateDirectory(GhostDir);
                string path = Path.Combine(GhostDir, ghost.ghostId + ".json");
                File.WriteAllText(path, JsonUtility.ToJson(ghost, true));
                return Task.FromResult(true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Ghost] Upload failed: {e.Message}");
                return Task.FromResult(false);
            }
        }

        public Task<GhostData> DownloadGhostAsync(string ghostId)
        {
            try
            {
                string path = Path.Combine(GhostDir, ghostId + ".json");
                if (!File.Exists(path)) return Task.FromResult<GhostData>(null);
                return Task.FromResult(JsonUtility.FromJson<GhostData>(File.ReadAllText(path)));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Ghost] Download failed: {e.Message}");
                return Task.FromResult<GhostData>(null);
            }
        }

        public Task<List<GhostData>> DownloadTopGhostsAsync(string trackId, int count)
        {
            var result = new List<GhostData>();
            try
            {
                Directory.CreateDirectory(GhostDir);
                foreach (var file in Directory.GetFiles(GhostDir, "*.json"))
                {
                    var g = JsonUtility.FromJson<GhostData>(File.ReadAllText(file));
                    if (g != null && g.trackId == trackId) result.Add(g);
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Ghost] List failed: {e.Message}"); }
            result = result.OrderBy(g => g.totalTime).Take(count).ToList();
            return Task.FromResult(result);
        }
    }

    public readonly struct GhostRaceResult { public readonly bool PlayerWon; public readonly float PlayerTime; public readonly float GhostTime; public readonly float Difference; public GhostRaceResult(bool won, float p, float g) { PlayerWon = won; PlayerTime = p; GhostTime = g; Difference = p - g; } }

    /// <summary>
    /// Module 11 Phase 1 - ghost races. Records the player's best run per
    /// track, replays it as a translucent rival, and can download other
    /// players' ghosts through ICloudGhostProvider (local stub today).
    /// </summary>
    public class GhostRaceSystem : MonoBehaviour
    {
        private static GhostRaceSystem _instance;
        public static GhostRaceSystem Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<GhostRaceSystem>();
                if (_instance == null)
                {
                    var go = new GameObject("GhostRaceSystem");
                    _instance = go.AddComponent<GhostRaceSystem>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ICloudGhostProvider CloudProvider { get; set; } = new LocalGhostProvider();
        public GhostData ActiveGhost { get; private set; }
        public GhostData PersonalBest { get; private set; }

        private string GhostDir => Path.Combine(Application.persistentDataPath, "ghosts");
        private string BestGhostPath(string trackId) => Path.Combine(GhostDir, "best_" + trackId + ".json");

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public GhostData SavePersonalBest(GhostData ghost)
        {
            if (ghost == null) return null;
            if (!GhostChecksum.Verify(ghost))
            {
                Debug.LogWarning("[Ghost] Refusing to save a ghost that fails checksum verification.");
                return null;
            }
            PersonalBest = ghost;
            try
            {
                Directory.CreateDirectory(GhostDir);
                string bestPath = BestGhostPath(ghost.trackId);
                if (File.Exists(bestPath))
                {
                    var existing = JsonUtility.FromJson<GhostData>(File.ReadAllText(bestPath));
                    if (existing != null && existing.totalTime <= ghost.totalTime) return existing;
                }
                File.WriteAllText(bestPath, JsonUtility.ToJson(ghost, true));
            }
            catch (Exception e) { Debug.LogWarning($"[Ghost] Save best failed: {e.Message}"); }
            _ = CloudProvider.UploadGhostAsync(ghost);
            return ghost;
        }

        public GhostData LoadPersonalBest(string trackId)
        {
            try
            {
                string path = BestGhostPath(trackId);
                if (!File.Exists(path)) return null;
                var ghost = JsonUtility.FromJson<GhostData>(File.ReadAllText(path));
                if (!GhostChecksum.Verify(ghost)) return null;
                PersonalBest = ghost;
                return ghost;
            }
            catch (Exception e) { Debug.LogWarning($"[Ghost] Load best failed: {e.Message}"); return null; }
        }

        public async Task<GhostData> LoadOpponentGhostAsync(string trackId, string ghostId = null)
        {
            if (!string.IsNullOrEmpty(ghostId))
            {
                var downloaded = await CloudProvider.DownloadGhostAsync(ghostId);
                if (downloaded != null && GhostChecksum.Verify(downloaded))
                {
                    ActiveGhost = downloaded;
                    return downloaded;
                }
            }
            var top = await CloudProvider.DownloadTopGhostsAsync(trackId, 5);
            var best = top.Where(g => g != null && GhostChecksum.Verify(g)).OrderBy(g => g.totalTime).FirstOrDefault();
            if (best != null) ActiveGhost = best;
            return best;
        }

        public GhostRaceResult EvaluateResult(float playerTime)
        {
            if (ActiveGhost == null) return new GhostRaceResult(true, playerTime, 0f);
            return new GhostRaceResult(playerTime < ActiveGhost.totalTime, playerTime, ActiveGhost.totalTime);
        }

        public List<GhostData> ListSavedGhosts(string trackId)
        {
            var result = new List<GhostData>();
            try
            {
                Directory.CreateDirectory(GhostDir);
                foreach (var file in Directory.GetFiles(GhostDir, "*.json"))
                {
                    if (file.Contains("best_")) continue;
                    var g = JsonUtility.FromJson<GhostData>(File.ReadAllText(file));
                    if (g != null && g.trackId == trackId) result.Add(g);
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Ghost] List failed: {e.Message}"); }
            return result.OrderBy(g => g.totalTime).ToList();
        }
    }
}
