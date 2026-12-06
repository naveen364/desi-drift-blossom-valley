using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Driving
{
    public class ControlSettings : MonoBehaviour
    {
        public TouchControls touchControls;

        public ControlMode CurrentMode { get; private set; } = ControlMode.AutoAssist;
        public bool AutoDriveAssist { get; private set; } = true;

        private ISaveService _save;
        private IInputService _input;

        private void Awake()
        {
            ServiceLocator.TryGet<ISaveService>(out _save);
            ServiceLocator.TryGet<IInputService>(out _input);
            LoadFromSave();
        }

        public void LoadFromSave()
        {
            if (_save != null && _save.Data != null)
            {
                CurrentMode = (ControlMode)Mathf.Clamp(_save.Data.controlMode, 0, 2);
                AutoDriveAssist = _save.Data.autoDriveAssist;
            }
            Apply();
        }

        public void SetControlMode(ControlMode mode)
        {
            CurrentMode = mode;
            Apply();
            Save();
        }

        public void SetControlMode(int modeIndex) => SetControlMode((ControlMode)Mathf.Clamp(modeIndex, 0, 2));

        public void SetAutoDriveAssist(bool enabled)
        {
            AutoDriveAssist = enabled;
            if (CurrentMode == ControlMode.AutoAssist && !enabled) CurrentMode = ControlMode.ManualButtons;
            Apply();
            Save();
        }

        public void CycleControlMode()
        {
            int next = ((int)CurrentMode + 1) % 3;
            SetControlMode((ControlMode)next);
        }

        private void Apply()
        {
            if (_input != null) { _input.Mode = CurrentMode; _input.AutoDriveAssist = AutoDriveAssist; }
            if (touchControls != null) touchControls.ApplyMode(CurrentMode, AutoDriveAssist);
        }

        private void Save()
        {
            if (_save == null || _save.Data == null) return;
            _save.Data.controlMode = (int)CurrentMode;
            _save.Data.autoDriveAssist = AutoDriveAssist;
            _ = _save.SaveAsync();
        }

        public string ModeDisplayName()
        {
            switch (CurrentMode)
            {
                case ControlMode.AutoAssist: return "Auto-Drive Assist";
                case ControlMode.ManualButtons: return "Manual Buttons";
                case ControlMode.Tilt: return "Tilt Steering";
                default: return "Auto-Drive Assist";
            }
        }
    }
}
