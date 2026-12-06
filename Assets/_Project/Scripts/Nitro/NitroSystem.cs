using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Nitro
{
    public enum NitroFillSource { Drift, NearMiss, Takedown, AirTime, NitroPad, Stunt, PerfectBurn, Start }

    public class NitroSystem : MonoBehaviour
    {
        [Header("Wiring")]
        public Driving.ArcadeCarController car;
        public PerfectBurn perfectBurn;
        public DhamakaBurst dhamaka;

        [Header("Tank")]
        public float maxTank = 100f;
        public float tank = 30f;
        public float drainRatePerSecond = 32f;
        public float burnTopSpeedMultiplier = 1.28f;
        public float burnAccelMultiplier = 1.35f;
        public bool holdToBurn = true;

        [Header("Fill Rates")]
        public float driftFillPerSecond = 12f;
        public float nearMissFill = 8f;
        public float takedownFill = 25f;
        public float airTimeFillPerSecond = 10f;
        public float padFill = 35f;

        public float TankNormalized => Mathf.Clamp01(tank / Mathf.Max(maxTank, 1f));
        public bool IsBurning { get; private set; }
        public bool IsFull => tank >= maxTank - 0.01f;
        public bool IsEmpty => tank <= 0.01f;
        public bool IsPerfectBurnActive { get; private set; }
        public float CurrentBoostMultiplier { get; private set; } = 1f;

        public event System.Action<float, float> OnTankChanged;
        public event System.Action OnBurnStarted;
        public event System.Action OnBurnEnded;
        public event System.Action OnTankFull;
        public event System.Action OnTankEmpty;

        private IInputService _input;
        private bool _wasFull;
        private bool _perfectBurnTimerActive;
        private float _perfectBurnTimer;

        private void Awake()
        {
            if (car == null) car = GetComponent<Driving.ArcadeCarController>();
            if (perfectBurn == null) perfectBurn = GetComponent<PerfectBurn>();
            if (dhamaka == null) dhamaka = GetComponent<DhamakaBurst>();
            ServiceLocator.TryGet<IInputService>(out _input);
            if (_input != null) _input.OnNitroTapped += HandleNitroTapped;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.OnNitroTapped -= HandleNitroTapped;
        }

        public void ConfigureFromStats(Driving.CarRuntimeStats stats)
        {
            if (stats == null) return;
            maxTank = stats.NitroCapacity;
            tank = Mathf.Clamp(tank, 0f, maxTank);
            burnTopSpeedMultiplier = 1f + stats.NitroPower * 0.055f;
        }

        private void Update()
        {
            bool wantBurn = false;
            if (_input != null)
            {
                if (holdToBurn) wantBurn = _input.IsNitroHeld;
                else wantBurn = IsBurning;
            }
            else wantBurn = Input.GetKey(KeyCode.LeftShift);

            if (dhamaka != null && dhamaka.IsActive) wantBurn = false;
            if (wantBurn && !IsEmpty && car != null && car.SpeedKmh > 5f) StartBurn();
            else if (!wantBurn || IsEmpty) StopBurn();

            if (IsBurning)
            {
                tank = Mathf.Max(0f, tank - drainRatePerSecond * Time.deltaTime);
                float mult = burnTopSpeedMultiplier;
                if (IsPerfectBurnActive) mult *= 1.22f;
                CurrentBoostMultiplier = mult;
                if (car != null) car.NitroBoostMultiplier = mult;
                if (IsEmpty) { StopBurn(); OnTankEmpty?.Invoke(); }
            }
            else if (!(dhamaka != null && dhamaka.IsActive))
            {
                CurrentBoostMultiplier = 1f;
                if (car != null && car.NitroBoostMultiplier < 1.05f) car.NitroBoostMultiplier = 1f;
            }

            if (_perfectBurnTimerActive)
            {
                _perfectBurnTimer -= Time.deltaTime;
                if (_perfectBurnTimer <= 0f) { _perfectBurnTimerActive = false; IsPerfectBurnActive = false; }
            }

            if (IsFull && !_wasFull) OnTankFull?.Invoke();
            _wasFull = IsFull;
            OnTankChanged?.Invoke(tank, maxTank);
        }

        private void HandleNitroTapped()
        {
            if (!holdToBurn)
            {
                if (IsBurning) StopBurnWithPerfectCheck();
                else if (!IsEmpty) StartBurn();
            }
        }

        public void StartBurn()
        {
            if (IsBurning || IsEmpty) return;
            IsBurning = true;
            if (perfectBurn != null) perfectBurn.BeginBurnWindow();
            OnBurnStarted?.Invoke();
            EventBus.Publish(new NitroBurnEvent(true, TankNormalized));
        }

        public void StopBurn()
        {
            if (!IsBurning) return;
            StopBurnWithPerfectCheck();
        }

        private void StopBurnWithPerfectCheck()
        {
            IsBurning = false;
            if (car != null) car.NitroBoostMultiplier = 1f;
            CurrentBoostMultiplier = 1f;
            if (perfectBurn != null && perfectBurn.EvaluateRelease())
            {
                IsPerfectBurnActive = true;
                _perfectBurnTimerActive = true;
                _perfectBurnTimer = perfectBurn.perfectDurationSeconds;
                if (car != null) car.NitroBoostMultiplier = burnTopSpeedMultiplier * 1.22f;
                EventBus.Publish(new PerfectBurnEvent(true, perfectBurn.perfectDurationSeconds));
            }
            OnBurnEnded?.Invoke();
            EventBus.Publish(new NitroBurnEvent(false, TankNormalized));
        }

        public void AddNitro(float amount, NitroFillSource source)
        {
            if (amount <= 0f) return;
            if (dhamaka != null && dhamaka.IsActive) return;
            float before = tank;
            tank = Mathf.Clamp(tank + amount, 0f, maxTank);
            EventBus.Publish(new NitroFilledEvent(source, tank - before, TankNormalized));
        }

        public void AddNitroFromDrift(float amount) => AddNitro(amount, NitroFillSource.Drift);
        public void ConsumeAll() { tank = 0f; StopBurn(); }
        public void RefillFull() { tank = maxTank; }
        public void Refill(float amount) => AddNitro(amount, NitroFillSource.Start);
    }

    public readonly struct NitroBurnEvent { public readonly bool Burning; public readonly float TankNormalized; public NitroBurnEvent(bool b, float t) { Burning = b; TankNormalized = t; } }
    public readonly struct NitroFilledEvent { public readonly NitroFillSource Source; public readonly float Amount; public readonly float TankNormalized; public NitroFilledEvent(NitroFillSource s, float a, float t) { Source = s; Amount = a; TankNormalized = t; } }
    public readonly struct PerfectBurnEvent { public readonly bool Success; public readonly float DurationSeconds; public PerfectBurnEvent(bool s, float d) { Success = s; DurationSeconds = d; } }
}
