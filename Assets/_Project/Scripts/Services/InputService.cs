using System;
using UnityEngine;

namespace DesiDrift.Services
{
    public enum ControlMode { AutoAssist, ManualButtons, Tilt }

    public interface IInputService
    {
        void Initialize();
        float Steering { get; }
        float Throttle { get; }
        bool IsDriftHeld { get; }
        bool IsNitroHeld { get; }
        bool IsBrakeHeld { get; }
        ControlMode Mode { get; set; }
        bool AutoDriveAssist { get; set; }
        event Action OnPausePressed;
        event Action OnDriftTapped;
        event Action OnNitroTapped;
        void SetTouchSteering(float value);
        void SetTouchDrift(bool held);
        void SetTouchNitro(bool held);
        void SetTouchBrake(bool held);
        void TapDrift();
        void TapNitro();
        void PressPause();
    }

    public class InputService : MonoBehaviour, IInputService
    {
        public float Steering { get; private set; }
        public float Throttle { get; private set; } = 1f;
        public bool IsDriftHeld { get; private set; }
        public bool IsNitroHeld { get; private set; }
        public bool IsBrakeHeld { get; private set; }
        public ControlMode Mode { get; set; } = ControlMode.AutoAssist;
        public bool AutoDriveAssist { get; set; } = true;
        public event Action OnPausePressed;
        public event Action OnDriftTapped;
        public event Action OnNitroTapped;

        private float _touchSteering;
        private bool _touchActive;

        public void Initialize() { Mode = ControlMode.AutoAssist; }

        private void Update()
        {
            float keyboardSteer = Input.GetAxis("Horizontal");
            if (Mathf.Abs(keyboardSteer) > 0.01f) { Steering = keyboardSteer; _touchActive = false; }
            else if (_touchActive) Steering = _touchSteering;
            else if (Mode == ControlMode.Tilt) Steering = Mathf.Clamp(Input.acceleration.x, -1f, 1f);
            else Steering = 0f;

            if (Input.GetKeyDown(KeyCode.Space)) TapDrift();
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) TapNitro();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) PressPause();

            IsDriftHeld = Input.GetKey(KeyCode.Space) || IsDriftHeld && _touchActive;
            IsNitroHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            IsBrakeHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            Throttle = IsBrakeHeld ? 0f : 1f;
        }

        public void SetTouchSteering(float value) { _touchSteering = Mathf.Clamp(value, -1f, 1f); _touchActive = true; }
        public void SetTouchDrift(bool held) => IsDriftHeld = held;
        public void SetTouchNitro(bool held) => IsNitroHeld = held;
        public void SetTouchBrake(bool held) => IsBrakeHeld = held;
        public void TapDrift() => OnDriftTapped?.Invoke();
        public void TapNitro() => OnNitroTapped?.Invoke();
        public void PressPause() => OnPausePressed?.Invoke();
    }
}
