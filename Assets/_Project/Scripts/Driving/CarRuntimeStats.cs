using UnityEngine;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Driving
{
    [System.Serializable]
    public class CarRuntimeStats
    {
        public float TopSpeedMs = 50f;
        public float TopSpeedKmh => TopSpeedMs * 3.6f;
        public float Acceleration = 18f;
        public float BrakeForce = 32f;
        public float Handling = 5f;
        public float Grip = 9f;
        public float DriftGrip = 3.2f;
        public float SteeringSpeed = 2.4f;
        public float MaxSteerAngle = 28f;
        public float NitroPower = 5f;
        public float NitroCapacity = 100f;
        public int NitroTier = 1;
        public float Downforce = 6f;
        public float SuspensionStiffness = 28000f;
        public float SuspensionDamping = 3200f;
        public float SuspensionRestLength = 0.45f;
        public float WheelRadius = 0.34f;
    }

    public static class CarStatsResolver
    {
        public static CarRuntimeStats FromCarData(CarData car, CarProgress progress = null)
        {
            var s = new CarRuntimeStats();
            if (car == null) return s;
            int stars = progress != null ? progress.stars : 0;
            int topLv = progress != null ? progress.topSpeedLevel : 0;
            int accLv = progress != null ? progress.accelLevel : 0;
            int hanLv = progress != null ? progress.handlingLevel : 0;
            int nitLv = progress != null ? progress.nitroLevel : 0;
            float starBoost = 1f + stars * 0.06f;
            s.TopSpeedMs = (car.topSpeedKmh / 3.6f) * starBoost * (1f + topLv * 0.04f);
            s.Acceleration = (10f + car.acceleration * 2.2f) * (1f + accLv * 0.05f) * starBoost;
            s.Handling = car.handling * (1f + hanLv * 0.05f);
            s.Grip = 6f + car.handling * 0.7f;
            s.DriftGrip = s.Grip * 0.36f;
            s.SteeringSpeed = 1.8f + car.handling * 0.12f;
            s.MaxSteerAngle = 34f - car.handling * 0.8f;
            s.NitroPower = car.nitroPower * (1f + nitLv * 0.08f);
            s.NitroCapacity = car.nitroCapacity;
            s.NitroTier = NitroTierForStars(stars);
            s.NitroCapacity += (s.NitroTier - 1) * 10f;
            s.BrakeForce = 30f + car.handling * 1.5f;
            return s;
        }

        public static int NitroTierForStars(int stars)
        {
            if (stars <= 0) return 1;
            if (stars == 1) return 2;
            if (stars == 2) return 3;
            if (stars == 3) return 4;
            return 5;
        }

        public static CarProgress FindProgress(ISaveService save, string carId)
        {
            if (save == null || save.Data == null || save.Data.carProgress == null) return null;
            foreach (var p in save.Data.carProgress)
                if (p != null && p.carId == carId) return p;
            return null;
        }
    }
}
