using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DesiDrift.Core;

namespace DesiDrift.UI
{
    /// <summary>
    /// Screen stack + toast + orientation. Portrait for every menu screen,
    /// landscape for Race / PreRace. Register screens in the inspector or
    /// let them self-register in BaseScreen.Awake via RegisterScreen().
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Screens (assign in inspector; self-registration is the fallback)")]
        [SerializeField] private List<BaseScreen> screens = new List<BaseScreen>();
        [SerializeField] private Canvas mainCanvas;
        [SerializeField] private CanvasScaler canvasScaler;
        [SerializeField] private GameObject toastPrefab;
        [SerializeField] private Transform toastRoot;

        public event Action<GameState> OnOrientationChanged;

        private readonly Stack<BaseScreen> _stack = new Stack<BaseScreen>();
        private BaseScreen _current;
        private Coroutine _toastCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (mainCanvas == null) mainCanvas = FindObjectOfType<Canvas>();
            ApplyOrientation(GameState.MainMenu);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StateMachine.OnStateChanged += OnGameStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null && GameManager.Instance.StateMachine != null)
                GameManager.Instance.StateMachine.OnStateChanged -= OnGameStateChanged;
        }

        private readonly Dictionary<GameState, BaseScreen> _screensByState = new Dictionary<GameState, BaseScreen>();

        public void RegisterScreen(BaseScreen screen)
        {
            if (screen != null && !screens.Contains(screen)) screens.Add(screen);
        }

        /// <summary>Screens call this from Awake with their stateForThisScreen value (protected in BaseScreen).</summary>
        public void RegisterScreen(BaseScreen screen, GameState state)
        {
            RegisterScreen(screen);
            _screensByState[state] = screen;
        }

        public void ShowScreen<T>() where T : BaseScreen
        {
            foreach (var s in screens)
            {
                if (s is T target) { ShowScreen(target); return; }
            }
            Debug.LogWarning($"[UI] Screen {typeof(T).Name} is not registered.");
        }

        public void ShowScreen(BaseScreen screen)
        {
            if (screen == null) return;
            if (_current != null && _current != screen)
            {
                _current.Hide();
                _stack.Push(_current);
            }
            _current = screen;
            _current.Show();
        }

        public void ShowScreenByState(GameState state)
        {
            if (_screensByState.TryGetValue(state, out var screen)) ShowScreen(screen);
        }

        public bool GoBack()
        {
            if (_stack.Count == 0) return false;
            if (_current != null) _current.Hide();
            _current = _stack.Pop();
            _current.Show();
            return true;
        }

        public void ClearStack()
        {
            _stack.Clear();
            _current = null;
        }

        private void OnGameStateChanged(GameState from, GameState to)
        {
            ApplyOrientation(to);
            ShowScreenByState(to);
        }

        public void ApplyOrientation(GameState state)
        {
            bool landscape = state == GameState.Race || state == GameState.PreRace;
            Screen.orientation = landscape ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;
            if (canvasScaler != null)
            {
                canvasScaler.referenceResolution = landscape ? new Vector2(1920, 1080) : new Vector2(1080, 1920);
                canvasScaler.matchWidthOrHeight = landscape ? 1f : 0f;
            }
            OnOrientationChanged?.Invoke(state);
        }

        // ---------- Toast ----------
        public void ShowToast(string message, float durationSeconds = 2.5f)
        {
            if (toastPrefab != null && toastRoot != null)
            {
                var toast = Instantiate(toastPrefab, toastRoot);
                var text = toast.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = message;
                if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
                _toastCoroutine = StartCoroutine(HideToastAfter(toast, durationSeconds));
            }
            else Debug.Log($"[Toast] {message}");
        }

        private IEnumerator HideToastAfter(GameObject toast, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (toast != null) Destroy(toast);
        }

        public static string FormatTime(float seconds)
        {
            if (seconds <= 0f || float.IsInfinity(seconds)) return "--:--.---";
            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return $"{minutes:00}:{rest:00.000}";
        }

        public static string FormatCoins(int coins) => coins >= 1000000 ? $"{coins / 1000000f:0.0}M" : coins >= 1000 ? $"{coins / 1000f:0.0}K" : coins.ToString();
    }
}
