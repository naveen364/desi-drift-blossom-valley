using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Driving
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> OnHoldChanged;
        public void OnPointerDown(PointerEventData e) => OnHoldChanged?.Invoke(true);
        public void OnPointerUp(PointerEventData e) => OnHoldChanged?.Invoke(false);
        public void OnPointerExit(PointerEventData e) => OnHoldChanged?.Invoke(false);
    }

    public class TouchControls : MonoBehaviour
    {
        [Header("Manual Buttons")]
        public Button leftButton;
        public Button rightButton;
        public Button brakeButton;
        public Button driftButton;
        public Button nitroButton;
        public Button dhamakaButton;

        [Header("Auto-Assist")]
        public Button autoDriftButton;
        public Button autoNitroButton;
        public GameObject manualControlsRoot;
        public GameObject autoControlsRoot;

        [Header("Tilt")]
        public float tiltSensitivity = 1.6f;
        public float tiltDeadZone = 0.08f;
        public bool tiltEnabled;

        [Header("Steering Assist")]
        public float assistSmoothing = 6f;
        public float assistCentering = 1.2f;

        private IInputService _input;
        private float _manualSteer;
        private bool _leftHeld;
        private bool _rightHeld;
        private float _assistedSteer;

        private void Awake()
        {
            ServiceLocator.TryGet<IInputService>(out _input);
            WireHoldButton(leftButton, held => _leftHeld = held);
            WireHoldButton(rightButton, held => _rightHeld = held);
            WireHoldButton(brakeButton, held => _input?.SetTouchBrake(held));
            WireHoldButton(driftButton, held => _input?.SetTouchDrift(held));
            WireHoldButton(nitroButton, held => _input?.SetTouchNitro(held));
            if (driftButton != null) driftButton.onClick.AddListener(() => _input?.TapDrift());
            if (nitroButton != null) nitroButton.onClick.AddListener(() => _input?.TapNitro());
            if (autoDriftButton != null) autoDriftButton.onClick.AddListener(() => _input?.TapDrift());
            if (autoNitroButton != null) autoNitroButton.onClick.AddListener(() => _input?.TapNitro());
            if (dhamakaButton != null) dhamakaButton.onClick.AddListener(() => EventBus.Publish(new DhamakaRequestedEvent()));
        }

        private void WireHoldButton(Button button, System.Action<bool> action)
        {
            if (button == null) return;
            var hold = button.gameObject.GetComponent<HoldButton>();
            if (hold == null) hold = button.gameObject.AddComponent<HoldButton>();
            hold.OnHoldChanged += action;
        }

        private void Update()
        {
            if (_input == null) return;
            switch (_input.Mode)
            {
                case ControlMode.ManualButtons:
                    _manualSteer = _leftHeld ? -1f : _rightHeld ? 1f : 0f;
                    _input.SetTouchSteering(_manualSteer);
                    break;
                case ControlMode.Tilt:
                    if (tiltEnabled && SystemInfo.supportsAccelerometer)
                    {
                        float tilt = Input.acceleration.x * tiltSensitivity;
                        if (Mathf.Abs(tilt) < tiltDeadZone) tilt = 0f;
                        _input.SetTouchSteering(Mathf.Clamp(tilt, -1f, 1f));
                    }
                    break;
                case ControlMode.AutoAssist:
                default:
                    float raw = _leftHeld ? -1f : _rightHeld ? 1f : 0f;
                    if (Mathf.Abs(raw) > 0.01f) _assistedSteer = Mathf.Lerp(_assistedSteer, raw, Time.deltaTime * assistSmoothing);
                    else _assistedSteer = Mathf.Lerp(_assistedSteer, 0f, Time.deltaTime * assistCentering);
                    _input.SetTouchSteering(Mathf.Clamp(_assistedSteer, -1f, 1f));
                    break;
            }
        }

        public void ApplyMode(ControlMode mode, bool autoAssist)
        {
            if (_input != null) { _input.Mode = mode; _input.AutoDriveAssist = autoAssist; }
            tiltEnabled = mode == ControlMode.Tilt;
            if (manualControlsRoot != null) manualControlsRoot.SetActive(mode == ControlMode.ManualButtons || mode == ControlMode.Tilt);
            if (autoControlsRoot != null) autoControlsRoot.SetActive(mode == ControlMode.AutoAssist);
            if (leftButton != null) leftButton.gameObject.SetActive(mode != ControlMode.AutoAssist);
            if (rightButton != null) rightButton.gameObject.SetActive(mode != ControlMode.AutoAssist);
            if (brakeButton != null) brakeButton.gameObject.SetActive(mode != ControlMode.AutoAssist);
        }

        public void SetDhamakaAvailable(bool available)
        {
            if (dhamakaButton != null) dhamakaButton.interactable = available;
        }
    }

    public readonly struct DhamakaRequestedEvent { }
}
