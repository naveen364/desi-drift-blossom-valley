using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DesiDrift.Data;

namespace DesiDrift.Cars
{
    /// <summary>
    /// Module 4: central registry for all 12 fictional cars.
    /// Assign the 12 CarData assets in the inspector. If the list is empty
    /// (e.g. before the .asset files in ScriptableObjects/Cars/ are generated),
    /// the database builds runtime copies from CarCatalog so the game still runs.
    /// </summary>
    [CreateAssetMenu(fileName = "CarDatabase", menuName = "Desi Drift/Car Database")]
    public class CarDatabase : ScriptableObject
    {
        [SerializeField] private List<CarData> cars = new List<CarData>();

        public IReadOnlyList<CarData> AllCars => cars;
        public int Count => cars.Count;

        private void OnEnable()
        {
            if (cars == null) cars = new List<CarData>();
            if (cars.Count == 0) PopulateFromCatalog();
        }

        public void PopulateFromCatalog()
        {
            cars.Clear();
            foreach (var def in CarCatalog.All)
            {
                var data = CreateInstance<CarData>();
                data.carId = def.CarId;
                data.displayName = def.DisplayName;
                data.carClass = def.CarClass;
                data.description = def.Description;
                data.topSpeedKmh = def.TopSpeedKmh;
                data.acceleration = def.Acceleration;
                data.handling = def.Handling;
                data.nitroPower = def.NitroPower;
                data.nitroCapacity = def.NitroCapacity;
                data.priceCoins = def.PriceCoins;
                data.priceTokens = def.PriceTokens;
                data.blueprintCost = def.BlueprintCost;
                data.unlockLevel = def.UnlockLevel;
                data.bodyColor = def.BodyColor;
                data.maxUpgradeStars = 5;
                data.name = def.CarId;
                cars.Add(data);
            }
        }

        public CarData GetById(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return null;
            return cars.FirstOrDefault(c => c != null && c.carId == carId);
        }

        public bool TryGetById(string carId, out CarData car)
        {
            car = GetById(carId);
            return car != null;
        }

        public List<CarData> GetByClass(CarClass carClass)
        {
            return cars.Where(c => c != null && c.carClass == carClass)
                .OrderBy(c => c.topSpeedKmh).ToList();
        }

        public List<CarData> GetByMaxClass(CarClass maxClass)
        {
            return cars.Where(c => c != null && c.carClass <= maxClass)
                .OrderBy(c => c.carClass).ThenBy(c => c.topSpeedKmh).ToList();
        }

        public List<CarData> GetAffordable(int coins, int tokens)
        {
            return cars.Where(c => c != null && c.priceCoins <= coins && c.priceTokens <= tokens).ToList();
        }

        public CarData GetStarterCar()
        {
            return GetById("hatch_desi_01") ?? cars.FirstOrDefault();
        }

        public CarData GetNextCarInClass(CarData current)
        {
            if (current == null) return null;
            var same = GetByClass(current.carClass);
            int index = same.IndexOf(current);
            return index >= 0 && index + 1 < same.Count ? same[index + 1] : null;
        }
    }
}
