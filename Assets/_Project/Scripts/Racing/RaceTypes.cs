using System.Collections.Generic;
using UnityEngine;
using RaceType = DesiDrift.Data.RaceType;

namespace DesiDrift.Racing
{
    // INTEGRATION FIX: the RaceType enum that used to be defined here is deleted.
    // Canonical RaceType is DesiDrift.Data.RaceType (Scripts/Data/CarData.cs),
    // brought in via the using alias above. It has the identical seven values
    // (Circuit, Sprint, Elimination, TimeTrial, Takedown, Drift, CarHunt), so
    // RaceManager, RaceTypeRules and RaceEventData now share one enum and a
    // Data.RaceType can be passed to Racing code without conversion.

    public class RaceTypeRules
    {
        public RaceType Type { get; }
        public int TotalLaps { get; }
        public bool IsElimination { get; }
        public bool IsTimed { get; }
        public bool CountsTakedownsForScore { get; }
        public string ObjectiveText { get; }

        public RaceTypeRules(RaceType type, int laps)
        {
            Type = type;
            TotalLaps = type == RaceType.Sprint ? 1 : Mathf.Max(1, laps);
            IsElimination = type == RaceType.Elimination;
            IsTimed = type == RaceType.TimeTrial;
            CountsTakedownsForScore = type == RaceType.Takedown || type == RaceType.Circuit;
            ObjectiveText = type switch
            {
                RaceType.Circuit => $"Finish {TotalLaps} laps in 1st place.",
                RaceType.Sprint => "First to the finish line wins.",
                RaceType.Elimination => "Last place is eliminated every lap. Survive to the end.",
                RaceType.TimeTrial => "Beat the target time. No rivals, just the clock.",
                RaceType.Takedown => "Wreck as many rivals as you can before the finish.",
                RaceType.Drift => "Score the most drift points before the finish.",
                RaceType.CarHunt => "Beat the target car to win it.",
                _ => "Finish in 1st place."
            };
        }

        public static RaceTypeRules For(RaceType type, int laps) => new RaceTypeRules(type, laps);
    }

    public class EliminationTracker
    {
        private readonly List<RaceParticipant> _participants;
        private readonly HashSet<int> _eliminated = new HashSet<int>();
        private int _lastLapChecked = 0;

        public EliminationTracker(List<RaceParticipant> participants) { _participants = participants; }
        public IReadOnlyCollection<int> EliminatedIds => _eliminated;
        public bool IsEliminated(int participantId) => _eliminated.Contains(participantId);

        public int CheckLapEnd(int completedLap, List<RaceParticipant> positionsOrdered)
        {
            if (completedLap <= _lastLapChecked) return -1;
            _lastLapChecked = completedLap;
            if (positionsOrdered == null || positionsOrdered.Count == 0) return -1;
            var last = positionsOrdered[positionsOrdered.Count - 1];
            if (last == null || _eliminated.Contains(last.participantId)) return -1;
            if (positionsOrdered.Count - _eliminated.Count <= 1) return -1;
            _eliminated.Add(last.participantId);
            return last.participantId;
        }
    }

    [System.Serializable]
    public class RaceParticipant
    {
        public int participantId;
        public string displayName;
        public bool isPlayer;
        public Transform carTransform;
        public Rigidbody carRigidbody;
        public float distanceAlongTrack;
        public int currentLap = 1;
        public int nextCheckpointIndex;
        public int takedowns;
        public float driftScore;
        public bool finished;
        public float finishTime;
        public bool eliminated;

        public float ProgressScore(float trackLength) => (currentLap - 1) * trackLength + distanceAlongTrack;
    }
}
