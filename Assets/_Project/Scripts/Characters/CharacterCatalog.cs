using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: single source of truth for the 8 original characters.
    /// Mirrored in ScriptableObjects/Characters/*.json. All catchphrases are
    /// original lines written for this game - no real people, no trademarked
    /// characters, no copyrighted catchphrases.
    /// </summary>
    public readonly struct CharacterDefinition
    {
        public readonly string CharacterId;
        public readonly string DisplayName;
        public readonly string Catchphrase;
        public readonly string PassiveAbilityId;
        public readonly string PassiveDescription;
        public readonly string Bio;
        public readonly int UnlockCostCoins;
        public readonly int ShardCost;
        public readonly bool IsSecretUnlock;
        public readonly Color ThemeColor;

        public CharacterDefinition(string characterId, string displayName, string catchphrase,
            string passiveAbilityId, string passiveDescription, string bio,
            int unlockCostCoins, int shardCost, bool isSecretUnlock, Color themeColor)
        {
            CharacterId = characterId; DisplayName = displayName; Catchphrase = catchphrase;
            PassiveAbilityId = passiveAbilityId; PassiveDescription = passiveDescription; Bio = bio;
            UnlockCostCoins = unlockCostCoins; ShardCost = shardCost; IsSecretUnlock = isSecretUnlock;
            ThemeColor = themeColor;
        }
    }

    public static class CharacterCatalog
    {
        public static readonly IReadOnlyList<CharacterDefinition> All = new List<CharacterDefinition>
        {
            new CharacterDefinition("chai_chacha", "Chai Chacha", "Ek chai, phir race jeetenge!",
                "chai_break", "Chai Break: sipping chai refills a little nitro. Triggers automatically when the tank is low.",
                "Roadside tea-seller uncle. Kettle in one hand, steering wheel in the other. Has never lost a race he finished.",
                0, 0, false, new Color(0.85f, 0.45f, 0.10f)),
            new CharacterDefinition("sharmaji_beta", "Sharmaji ka Beta", "Line perfect, speed perfect!",
                "racing_line", "Racing-Line Assist: a glowing ideal line appears on the road and steering assist is stronger.",
                "The neighbour's perfect overachiever. Tops every exam, tops every leaderboard, reminds you about it constantly.",
                15000, 20, false, new Color(0.15f, 0.45f, 0.75f)),
            new CharacterDefinition("jugaad_bhaiya", "Jugaad Bhaiya", "Spanner hai toh solution hai!",
                "crash_shield", "Crash Shield: one crash per race is completely absorbed. The shield then needs a race to recharge.",
                "Neighbourhood mechanic. Can fix anything with a spanner, tape and confidence. His cars should not work, but they do.",
                20000, 20, false, new Color(0.55f, 0.85f, 0.25f)),
            new CharacterDefinition("drama_aunty", "Drama Aunty", "Arre, yeh kya ho gaya!",
                "slowmo_dodge", "Slow-Mo Dodge: time slows to 35% for 1.2 seconds so you can dodge a crash. 20 second cooldown.",
                "Over-dramatic serial-style aunty. Treats every overtake like a season finale cliffhanger. Never blinks first.",
                25000, 25, false, new Color(0.75f, 0.20f, 0.55f)),
            new CharacterDefinition("pehelwan_pappu", "Pehelwan Pappu", "Dum hai toh takkar lo!",
                "strong_takedown", "Strong Takedowns: takedowns hit 50% harder and give 50% more score and nitro.",
                "Gym bro. Protein shake in the cup holder, dumbbells in the boot. Ramming rivals is his cardio.",
                30000, 25, false, new Color(0.75f, 0.10f, 0.10f)),
            new CharacterDefinition("wfh_techie", "WFH Techie", "Deploy ho gaya, ab race karte hain!",
                "nitro_jam", "Nitro Jam: briefly jams the nearest rival's nitro for 4 seconds. 25 second cooldown.",
                "Tired laptop-bag engineer. Joins the race from a standup meeting, camera off, nitro on.",
                35000, 30, false, new Color(0.20f, 0.60f, 0.60f)),
            new CharacterDefinition("reel_queen", "Reel Queen", "Lights, camera, drift!",
                "combo_multiplier", "Combo Multiplier: all combo score is doubled. Takedowns, drifts and near-misses pay double.",
                "Selfie-stick influencer. Films every race, posts every win, and drifts purely for the thumbnail.",
                40000, 30, false, new Color(0.95f, 0.35f, 0.60f)),
            new CharacterDefinition("sheru", "Sheru", "Bhow! Bhow! Vroom!",
                "launch_boost", "Launch Boost: +25% speed for the first 3 seconds of every race. Secret unlock - win 10 races.",
                "Street-dog mascot of Blossom Valley. Secret unlock. Rides shotgun, barks at rivals, never misses a start.",
                0, 50, true, new Color(0.90f, 0.70f, 0.25f)),
        };

        public static CharacterDefinition GetById(string characterId)
        {
            foreach (var def in All)
                if (def.CharacterId == characterId) return def;
            return All[0];
        }
    }
}
