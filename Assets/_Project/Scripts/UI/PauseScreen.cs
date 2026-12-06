using UnityEngine;
using UnityEngine.UI;
using DesiDrift.Core;

namespace DesiDrift.UI
{
    /// <summary>
    /// Pause overlay for the Race scene. Freezes time, offers resume /
    /// restart / settings / quit to menu. Restart re-launches the same
    /// RaceConfig stored in RaceSetup; quit returns to Main Menu.
    /// </summary>
    public class PauseScreen : BaseScreen
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button muteButton;

        private bool _isPaused;
        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (UIManager.Instance != null) UIManager.Instance.RegisterScreen(this, stateForThisScreen);
        }

        private void Start()
        {
            resumeButton?.onClick.AddListener(Resume);
            restartButton?.onClick.AddListener(RestartRace);
            settingsButton?.onClick.AddListener(() => UIManager.Instance?.ShowScreen<SettingsScreen>());
            quitButton?.onClick.AddListener(QuitToMenu);
            muteButton?.onClick.AddListener(ToggleMute);
            Hide();
        }

        public void Pause()
        {
            if (_isPaused) return;
            _isPaused = true;
            Time.timeScale = 0f;
            Show();
        }

        public void Resume()
        {
            if (!_isPaused) return;
            _isPaused = false;
            Time.timeScale = 1f;
            Hide();
        }

        private void RestartRace()
        {
            Time.timeScale = 1f;
            _isPaused = false;
            Hide();
            GameManager.Instance?.StateMachine.ChangeState(GameState.PreRace);
        }

        private void QuitToMenu()
        {
            Time.timeScale = 1f;
            _isPaused = false;
            Hide();
            GameManager.Instance?.StateMachine.ChangeState(GameState.MainMenu);
        }

        private void ToggleMute()
        {
            AudioListener.pause = !AudioListener.pause;
        }

        private void OnDestroy() => Time.timeScale = 1f;
    }
}
