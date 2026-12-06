using UnityEngine;
using DesiDrift.Data;
using DesiDrift.Nitro;
using DesiDrift.Services;
using DesiDrift.Core;

namespace DesiDrift.Driving
{
    public static class RaceCarFactory
    {
        public static GameObject BuildPlayerCar(CarData car, Transform spawnPoint)
        {
            GameObject root;
            if (car != null && car.carPrefab != null) root = Object.Instantiate(car.carPrefab, spawnPoint.position, spawnPoint.rotation);
            else
            {
                root = new GameObject(car != null ? car.displayName : "PlayerCar");
                root.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(root.transform);
                body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                body.transform.localScale = new Vector3(1.9f, 0.55f, 4.2f);
                body.name = "Body_Placeholder";
                var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cabin.transform.SetParent(root.transform);
                cabin.transform.localPosition = new Vector3(0f, 1.05f, -0.3f);
                cabin.transform.localScale = new Vector3(1.6f, 0.5f, 2f);
                cabin.name = "Cabin_Placeholder";
            }
            root.layer = LayerMask.NameToLayer("Player");
            if (root.GetComponent<Rigidbody>() == null) root.AddComponent<Rigidbody>();
            var controller = root.GetComponent<ArcadeCarController>();
            if (controller == null) controller = root.AddComponent<ArcadeCarController>();
            var nitro = root.GetComponent<NitroSystem>();
            if (nitro == null) nitro = root.AddComponent<NitroSystem>();
            var drift = root.GetComponent<DriftSystem>();
            if (drift == null) drift = root.AddComponent<DriftSystem>();
            var takedown = root.GetComponent<TakedownSystem>();
            if (takedown == null) takedown = root.AddComponent<TakedownSystem>();
            var stunt = root.GetComponent<StuntSystem>();
            if (stunt == null) stunt = root.AddComponent<StuntSystem>();
            var nearMiss = root.GetComponent<NearMissDetector>();
            if (nearMiss == null) nearMiss = root.AddComponent<NearMissDetector>();
            var fx = root.GetComponent<NitroFX>();
            if (fx == null) fx = root.AddComponent<NitroFX>();
            var perfect = root.GetComponent<PerfectBurn>();
            if (perfect == null) perfect = root.AddComponent<PerfectBurn>();
            var dhamaka = root.GetComponent<DhamakaBurst>();
            if (dhamaka == null) dhamaka = root.AddComponent<DhamakaBurst>();

            CarProgress progress = null;
            if (ServiceLocator.TryGet<ISaveService>(out var save) && car != null)
                progress = CarStatsResolver.FindProgress(save, car.carId);
            controller.ApplyCar(car, progress);
            nitro.ConfigureFromStats(controller.Stats);
            SetupWheelPoints(root, controller);
            WireSystems(root, controller, nitro, drift, takedown, stunt, nearMiss, fx, perfect, dhamaka);
            return root;
        }

        private static void SetupWheelPoints(GameObject root, ArcadeCarController controller)
        {
            if (controller.wheelPoints != null && controller.wheelPoints.Length == 4 && controller.wheelPoints[0] != null) return;
            Vector3[] offsets =
            {
                new Vector3(-0.85f, 0.45f, 1.35f),
                new Vector3(0.85f, 0.45f, 1.35f),
                new Vector3(-0.85f, 0.45f, -1.35f),
                new Vector3(0.85f, 0.45f, -1.35f)
            };
            controller.wheelPoints = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var wp = new GameObject($"Wheel_{i}").transform;
                wp.SetParent(root.transform);
                wp.localPosition = offsets[i];
                controller.wheelPoints[i] = wp;
            }
        }

        private static void WireSystems(GameObject root, ArcadeCarController controller, NitroSystem nitro, DriftSystem drift, TakedownSystem takedown, StuntSystem stunt, NearMissDetector nearMiss, NitroFX fx, PerfectBurn perfect, DhamakaBurst dhamaka)
        {
            drift.car = controller; drift.nitro = nitro;
            takedown.playerCar = controller; takedown.nitro = nitro;
            stunt.car = controller; stunt.nitro = nitro;
            nearMiss.playerCar = controller; nearMiss.takedown = takedown;
            nitro.car = controller; nitro.perfectBurn = perfect; nitro.dhamaka = dhamaka;
            fx.nitro = nitro; fx.car = controller;
            dhamaka.nitro = nitro; dhamaka.car = controller;
        }
    }
}
