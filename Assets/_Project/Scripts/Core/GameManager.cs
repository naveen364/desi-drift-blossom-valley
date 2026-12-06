using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Services;

namespace DesiDrift.Core
{
    public class GameManager : Singleton<GameManager>
    {
        [SerializeField] private GameStateMachine stateMachine;
        [SerializeField] private AudioService audioServicePrefab;
        [SerializeField] private InputService inputServicePrefab;

        public GameStateMachine StateMachine => stateMachine;
        public bool IsInitialized { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (stateMachine == null) stateMachine = gameObject.AddComponent<GameStateMachine>();
        }

        private async void Start() => await InitializeAsync();

        private async Task InitializeAsync()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var save = new SaveService();
            var analytics = new AnalyticsService();
            var economy = new EconomyService(save);
            var ads = new AdsService();
            var iap = new IAPService();

            ServiceLocator.Register<ISaveService>(save);
            ServiceLocator.Register<IAnalyticsService>(analytics);
            ServiceLocator.Register<IEconomyService>(economy);
            ServiceLocator.Register<IAdsService>(ads);
            ServiceLocator.Register<IIAPService>(iap);

            var audio = audioServicePrefab != null ? Instantiate(audioServicePrefab, transform) : gameObject.AddComponent<AudioService>();
            var input = inputServicePrefab != null ? Instantiate(inputServicePrefab, transform) : gameObject.AddComponent<InputService>();
            ServiceLocator.Register<IAudioService>(audio);
            ServiceLocator.Register<IInputService>(input);

            await save.InitializeAsync();
            await economy.InitializeAsync();
            audio.Initialize(save.Data.musicVolume, save.Data.sfxVolume, save.Data.musicMuted, save.Data.sfxMuted);
            input.Initialize();
            analytics.LogEvent("game_boot", new System.Collections.Generic.Dictionary<string, string> { { "version", Application.version } });

            IsInitialized = true;
            Debug.Log("[GameManager] All services initialized");
            await stateMachine.ChangeStateAsync(GameState.MainMenu);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && ServiceLocator.TryGet<ISaveService>(out var save)) _ = save.SaveAsync();
        }

        private void OnApplicationQuit()
        {
            if (ServiceLocator.TryGet<ISaveService>(out var save)) _ = save.SaveAsync();
        }
    }
}
