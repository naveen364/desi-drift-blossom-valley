using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Services
{
    public interface IAnalyticsService
    {
        void LogEvent(string eventName, Dictionary<string, string> parameters = null);
        void LogRaceStart(string trackId, string carId);
        void LogRaceEnd(string trackId, int position, int stars, int coinsEarned);
    }

    public class AnalyticsService : IAnalyticsService
    {
        public void LogEvent(string eventName, Dictionary<string, string> parameters = null)
        {
            var paramStr = parameters == null ? "" : string.Join(", ", parameters);
            Debug.Log($"[Analytics] {eventName} | {paramStr}");
        }

        public void LogRaceStart(string trackId, string carId) =>
            LogEvent("race_start", new Dictionary<string, string> { { "track", trackId }, { "car", carId } });

        public void LogRaceEnd(string trackId, int position, int stars, int coinsEarned) =>
            LogEvent("race_end", new Dictionary<string, string> { { "track", trackId }, { "position", position.ToString() }, { "stars", stars.ToString() }, { "coins", coinsEarned.ToString() } });
    }
}
