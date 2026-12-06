using UnityEngine;

namespace DesiDrift.Racing
{
    public enum AIDifficulty { Easy, Normal, Hard, Expert, Boss }

    [System.Serializable]
    public struct AIDifficultySettings
    {
        public AIDifficulty difficulty;
        public float topSpeedFactor;
        public float accelerationFactor;
        public float corneringFactor;
        public float rubberBandStrength;
        public float rubberBandMaxDistance;
        public float aggression;
        public float mistakeChance;
        public float reactionTime;
        public float nitroUseChance;

        public static AIDifficultySettings ForDifficulty(AIDifficulty d)
        {
            return d switch
            {
                AIDifficulty.Easy => new AIDifficultySettings { difficulty = d, topSpeedFactor = 0.82f, accelerationFactor = 0.85f, corneringFactor = 0.80f, rubberBandStrength = 0.35f, rubberBandMaxDistance = 120f, aggression = 0.25f, mistakeChance = 0.12f, reactionTime = 0.45f, nitroUseChance = 0.25f },
                AIDifficulty.Normal => new AIDifficultySettings { difficulty = d, topSpeedFactor = 0.92f, accelerationFactor = 0.93f, corneringFactor = 0.90f, rubberBandStrength = 0.55f, rubberBandMaxDistance = 160f, aggression = 0.50f, mistakeChance = 0.07f, reactionTime = 0.30f, nitroUseChance = 0.45f },
                AIDifficulty.Hard => new AIDifficultySettings { difficulty = d, topSpeedFactor = 1.00f, accelerationFactor = 1.00f, corneringFactor = 0.97f, rubberBandStrength = 0.75f, rubberBandMaxDistance = 200f, aggression = 0.70f, mistakeChance = 0.04f, reactionTime = 0.20f, nitroUseChance = 0.65f },
                AIDifficulty.Expert => new AIDifficultySettings { difficulty = d, topSpeedFactor = 1.06f, accelerationFactor = 1.05f, corneringFactor = 1.02f, rubberBandStrength = 0.90f, rubberBandMaxDistance = 240f, aggression = 0.85f, mistakeChance = 0.02f, reactionTime = 0.14f, nitroUseChance = 0.80f },
                AIDifficulty.Boss => new AIDifficultySettings { difficulty = d, topSpeedFactor = 1.10f, accelerationFactor = 1.08f, corneringFactor = 1.05f, rubberBandStrength = 0.60f, rubberBandMaxDistance = 180f, aggression = 0.95f, mistakeChance = 0.01f, reactionTime = 0.10f, nitroUseChance = 0.90f },
                _ => new AIDifficultySettings { difficulty = AIDifficulty.Normal, topSpeedFactor = 0.92f, accelerationFactor = 0.93f, corneringFactor = 0.90f, rubberBandStrength = 0.55f, rubberBandMaxDistance = 160f, aggression = 0.50f, mistakeChance = 0.07f, reactionTime = 0.30f, nitroUseChance = 0.45f }
            };
        }
    }
}
