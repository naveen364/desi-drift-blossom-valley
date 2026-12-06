using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Data;

namespace DesiDrift.Cars
{
    /// <summary>
    /// Module 4: the single source of truth for the 12 fictional cars.
    /// Every value here is mirrored in ScriptableObjects/Cars/*.json so an
    /// artist can generate the matching CarData .asset files, and in
    /// Scripts/Editor/CarCharacterDataGenerator.cs which does it in one click.
    /// No real car brands are used anywhere.
    /// </summary>
    public readonly struct CarDefinition
    {
        public readonly string CarId;
        public readonly string DisplayName;
        public readonly CarClass CarClass;
        public readonly string Description;
        public readonly int TopSpeedKmh;
        public readonly float Acceleration;
        public readonly float Handling;
        public readonly float NitroPower;
        public readonly float NitroCapacity;
        public readonly int PriceCoins;
        public readonly int PriceTokens;
        public readonly int BlueprintCost;
        public readonly int UnlockLevel;
        public readonly Color BodyColor;

        public CarDefinition(string carId, string displayName, CarClass carClass, string description,
            int topSpeedKmh, float acceleration, float handling, float nitroPower, float nitroCapacity,
            int priceCoins, int priceTokens, int blueprintCost, int unlockLevel, Color bodyColor)
        {
            CarId = carId; DisplayName = displayName; CarClass = carClass; Description = description;
            TopSpeedKmh = topSpeedKmh; Acceleration = acceleration; Handling = handling;
            NitroPower = nitroPower; NitroCapacity = nitroCapacity;
            PriceCoins = priceCoins; PriceTokens = priceTokens; BlueprintCost = blueprintCost;
            UnlockLevel = unlockLevel; BodyColor = bodyColor;
        }
    }

    public static class CarCatalog
    {
        public static readonly IReadOnlyList<CarDefinition> All = new List<CarDefinition>
        {
            // ---- Class D: starter tier ----
            new CarDefinition("hatch_desi_01", "Blossom Hatch", CarClass.D,
                "Cheerful hatchback tuner with cherry-blossom decals. The starter car every valley racer learns on.",
                182, 5.5f, 6.0f, 5.0f, 100f, 0, 0, 0, 1, new Color(0.95f, 0.45f, 0.55f)),
            new CarDefinition("rickshaw_rocket_01", "Tuk-Tuk Rocket", CarClass.D,
                "Auto-rickshaw racer with a strapped-on rocket canister and a very optimistic driver. Turns on a coin, wobbles at speed.",
                165, 6.5f, 4.5f, 6.0f, 110f, 8000, 0, 10, 1, new Color(0.95f, 0.75f, 0.10f)),
            new CarDefinition("city_spark_01", "Bijli Spark", CarClass.D,
                "Silent electric city car. Instant torque off the line, gentle top speed, sips nitro like chai.",
                175, 7.0f, 6.5f, 4.5f, 90f, 12000, 0, 10, 2, new Color(0.20f, 0.75f, 0.85f)),

            // ---- Class C: valley workhorses ----
            new CarDefinition("rally_monsoon_01", "Monsoon Rally", CarClass.C,
                "Mud-splattered rally car built for wet hairpins, tea-garden dirt and monsoon spray.",
                205, 6.5f, 7.5f, 5.5f, 100f, 25000, 0, 15, 3, new Color(0.15f, 0.45f, 0.75f)),
            new CarDefinition("trail_pahad_01", "Pahad Trailblazer", CarClass.C,
                "High-riding off-roader in the Thar style: chunky tyres, snorkel, roof rack and zero fear of potholes.",
                198, 6.0f, 6.0f, 5.0f, 100f, 28000, 0, 15, 3, new Color(0.45f, 0.30f, 0.15f)),
            new CarDefinition("chai_van_01", "Chai Van Express", CarClass.C,
                "A roadside chai van that learned to race. Huge nitro tank, kettle whistle for a horn, always delivers.",
                190, 5.0f, 5.5f, 7.0f, 140f, 22000, 0, 15, 4, new Color(0.85f, 0.45f, 0.10f)),

            // ---- Class B: crowd favourites ----
            new CarDefinition("muscle_dhol_01", "Dhol Muscle", CarClass.B,
                "Big-boned muscle car with a dhol-drum exhaust note. Brutal in a straight line, dramatic in corners.",
                235, 7.5f, 5.5f, 6.5f, 110f, 55000, 0, 20, 5, new Color(0.75f, 0.10f, 0.10f)),
            new CarDefinition("pickup_truckart_01", "Truck-Art Pickup", CarClass.B,
                "Pickup truck covered in hand-painted truck art: peacocks, flowers and 'Horn OK Please'. Heavy, proud, fast.",
                228, 7.0f, 6.0f, 6.0f, 110f, 60000, 0, 20, 6, new Color(0.95f, 0.55f, 0.05f)),
            new CarDefinition("scooter_rocket_01", "Scooter Rocket", CarClass.B,
                "A humble scooter with a rocket strapped underneath. Absurd acceleration, kart-like handling, tiny fuel tank of dignity.",
                215, 8.5f, 8.0f, 7.5f, 100f, 65000, 10, 20, 6, new Color(0.55f, 0.85f, 0.25f)),

            // ---- Class A: valley legends ----
            new CarDefinition("classic_nawab_01", "Nawab Classic", CarClass.A,
                "Vintage Ambassador-style saloon with chrome, cream leather and a chauffeur's calm. Old, heavy, deceptively quick.",
                250, 7.5f, 7.0f, 7.0f, 120f, 120000, 20, 30, 8, new Color(0.90f, 0.85f, 0.70f)),
            new CarDefinition("buggy_ret_01", "Ret Buggy", CarClass.A,
                "Desert dune buggy with sand tyres and a roll cage. Jumps further than anything else in the valley.",
                245, 8.0f, 8.5f, 6.5f, 110f, 130000, 20, 30, 8, new Color(0.90f, 0.70f, 0.25f)),

            // ---- Class S: the dream ----
            new CarDefinition("hyper_kamal_01", "Kamal Hyper GT", CarClass.S,
                "Lotus-petal hypercar, the fastest machine in Blossom Valley. Blossom-pink carbon, active aero, a nitro tank the size of a suitcase.",
                320, 9.5f, 9.0f, 9.5f, 150f, 300000, 450, 40, 10, new Color(0.95f, 0.35f, 0.60f)),
        };

        public static CarDefinition GetById(string carId)
        {
            foreach (var def in All)
                if (def.CarId == carId) return def;
            return All[0];
        }
    }
}
