using System;
using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Multiplayer
{
    public enum AntiCheatSeverity { None, Warning, Suspicious, Cheating }

    [Serializable]
    public class AntiCheatReport
    {
        public AntiCheatSeverity severity;
        public List<string> flags = new List<string>();
        public string playerId = "";
        public string trackId = "";
        public float observedValue;
        public float expectedMax;
    }

    [Serializable]
    public class PlayerReportEntry
    {
        public string reportedPlayerId;
        public string reporterPlayerId;
        public string reason;
        public string utcTime;
    }

    /// <summary>
    /// Module 11 - anti-cheat basics. Server-side validation is the real
    /// defence; this is the client-side sanity layer: impossible speeds,
    /// impossible lap times, nitro use beyond tank capacity, and teleports.
    /// It never bans on a single flag. Three separate suspicious results in
    /// one race, or three player reports, mark the result for review.
    /// </summary>
    public static class AntiCheatBasics
    {
        private static readonly List<PlayerReportEntry> _reports = new List<PlayerReportEntry>();
        private static readonly Dictionary<string, int> _suspiciousRaceCounts = new Dictionary<string, int>();

        public static float MaxSpeedForCar(int topSpeedKmh) => topSpeedKmh * 1.15f + 20f;

        public static bool ValidateSpeed(int carTopSpeedKmh, float observedSpeedKmh, out AntiCheatReport report)
        {
            report = new AntiCheatReport { observedValue = observedSpeedKmh, expectedMax = MaxSpeedForCar(carTopSpeedKmh) };
            if (observedSpeedKmh > report.expectedMax)
            {
                report.severity = AntiCheatSeverity.Suspicious;
                report.flags.Add($"Speed {observedSpeedKmh:F1} km/h exceeds max {report.expectedMax:F1} km/h for this car.");
                return false;
            }
            report.severity = AntiCheatSeverity.None;
            return true;
        }

        public static bool ValidateLapTime(string trackId, float lapTimeSeconds, out AntiCheatReport report)
        {
            report = new AntiCheatReport { trackId = trackId, observedValue = lapTimeSeconds };
            float minPossible = MinPossibleLapTime(trackId);
            report.expectedMax = minPossible;
            if (lapTimeSeconds < minPossible)
            {
                report.severity = AntiCheatSeverity.Cheating;
                report.flags.Add($"Lap time {lapTimeSeconds:F2}s is below the minimum possible {minPossible:F2}s for {trackId}.");
                return false;
            }
            if (lapTimeSeconds > 600f)
            {
                report.severity = AntiCheatSeverity.Warning;
                report.flags.Add($"Lap time {lapTimeSeconds:F2}s is unusually long; possible idle farming.");
                return false;
            }
            report.severity = AntiCheatSeverity.None;
            return true;
        }

        public static float MinPossibleLapTime(string trackId)
        {
            switch (trackId)
            {
                case "blossom_avenue": return 55f;
                case "hairpin_heaven": return 70f;
                case "monastery_loop": return 65f;
                case "cliffside_waterfall": return 75f;
                case "tea_garden_circuit": return 60f;
                case "neon_bazaar_night": return 58f;
                default: return 50f;
            }
        }

        public static bool ValidateNitroUsage(float nitroTankCapacity, float nitroSecondsUsed, float raceDurationSeconds, out AntiCheatReport report)
        {
            report = new AntiCheatReport { observedValue = nitroSecondsUsed, expectedMax = nitroTankCapacity };
            float maxPossible = raceDurationSeconds * 0.6f + nitroTankCapacity;
            if (nitroSecondsUsed > maxPossible)
            {
                report.severity = AntiCheatSeverity.Suspicious;
                report.flags.Add($"Nitro used {nitroSecondsUsed:F1}s exceeds the maximum possible {maxPossible:F1}s in this race.");
                return false;
            }
            report.severity = AntiCheatSeverity.None;
            return true;
        }

        public static bool ValidatePositionDelta(Vector3 previous, Vector3 current, float deltaTime, int carTopSpeedKmh, out AntiCheatReport report)
        {
            report = new AntiCheatReport();
            float distance = Vector3.Distance(previous, current);
            float maxDistance = (carTopSpeedKmh / 3.6f) * deltaTime * 1.3f + 5f;
            report.observedValue = distance;
            report.expectedMax = maxDistance;
            if (distance > maxDistance)
            {
                report.severity = AntiCheatSeverity.Suspicious;
                report.flags.Add($"Moved {distance:F1}m in {deltaTime:F2}s, max possible is {maxDistance:F1}m. Possible teleport.");
                return false;
            }
            report.severity = AntiCheatSeverity.None;
            return true;
        }

        public static AntiCheatReport ValidateRaceResult(string playerId, string trackId, int carTopSpeedKmh, float raceTime, float bestLap, float maxSpeedObserved, float nitroSecondsUsed)
        {
            var report = new AntiCheatReport { playerId = playerId, trackId = trackId, severity = AntiCheatSeverity.None };
            if (!ValidateSpeed(carTopSpeedKmh, maxSpeedObserved, out var speedReport)) { report.flags.AddRange(speedReport.flags); report.severity = speedReport.severity; }
            if (!ValidateLapTime(trackId, bestLap, out var lapReport)) { report.flags.AddRange(lapReport.flags); report.severity = lapReport.severity; }
            if (!ValidateNitroUsage(100f, nitroSecondsUsed, raceTime, out var nitroReport)) { report.flags.AddRange(nitroReport.flags); if (report.severity < nitroReport.severity) report.severity = nitroReport.severity; }
            if (report.flags.Count >= 2) report.severity = AntiCheatSeverity.Cheating;
            if (report.severity != AntiCheatSeverity.None)
            {
                if (!_suspiciousRaceCounts.ContainsKey(playerId)) _suspiciousRaceCounts[playerId] = 0;
                _suspiciousRaceCounts[playerId]++;
            }
            return report;
        }

        public static bool IsFlaggedForReview(string playerId)
        {
            return _suspiciousRaceCounts.TryGetValue(playerId, out int count) && count >= 3;
        }

        public static void ReportPlayer(string reportedPlayerId, string reporterPlayerId, string reason)
        {
            if (string.IsNullOrEmpty(reportedPlayerId) || string.IsNullOrEmpty(reason)) return;
            _reports.Add(new PlayerReportEntry
            {
                reportedPlayerId = reportedPlayerId,
                reporterPlayerId = reporterPlayerId,
                reason = reason,
                utcTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            });
            if (ServiceLocator.TryGet<IAnalyticsService>(out var analytics))
                analytics.LogEvent("player_reported", new Dictionary<string, string> { { "reported", reportedPlayerId }, { "reason", reason } });
            Debug.Log($"[AntiCheat] Player {reportedPlayerId} reported: {reason}. Total reports for this player: {GetReportCount(reportedPlayerId)}");
        }

        public static int GetReportCount(string playerId)
        {
            int count = 0;
            foreach (var r in _reports)
                if (r.reportedPlayerId == playerId) count++;
            return count;
        }

        public static bool IsPlayerReportBlocked(string playerId) => GetReportCount(playerId) >= 3;
        public static List<PlayerReportEntry> GetAllReports() => new List<PlayerReportEntry>(_reports);
    }
}
