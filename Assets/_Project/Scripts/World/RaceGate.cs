using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.World
{
    public class RaceGate : MonoBehaviour
    {
        [Header("Race")]
        [SerializeField] private TrackData track;
        [SerializeField] private string trackIdOverride = "blossom_avenue";
        [SerializeField] private string displayName = "Blossom Avenue Sprint Gate";
        [SerializeField] private float triggerRadius = 7f;
        [SerializeField] private GameObject promptUI;
        [SerializeField] private AudioClip gateChime;

        public string TrackId => track != null ? track.trackId : trackIdOverride;
        public bool IsPlayerInGate { get; private set; }
        public bool IsLoading { get; private set; }

        private Transform _player;
        private bool _promptShown;

        private void Awake()
        {
            if (promptUI != null) promptUI.SetActive(false);
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _player = player.transform;
        }

        public void SetPlayer(Transform player) => _player = player;
        public void SetTrack(TrackData data) { track = data; if (data != null) trackIdOverride = data.trackId; }

        private void Update()
        {
            if (_player == null) return;
            bool inside = Vector3.Distance(_player.position, transform.position) < triggerRadius;
            if (inside != IsPlayerInGate)
            {
                IsPlayerInGate = inside;
                if (promptUI != null) promptUI.SetActive(inside);
                _promptShown = inside;
            }
            if (inside && Input.GetKeyDown(KeyCode.E)) _ = EnterRaceAsync();
        }

        public void OnGateButtonPressed() { if (IsPlayerInGate) _ = EnterRaceAsync(); }

        public async Task EnterRaceAsync()
        {
            if (IsLoading) return;
            IsLoading = true;
            Debug.Log($"[RaceGate] Entering race on {TrackId} from gate {displayName}");
            if (ServiceLocator.TryGet<IAudioService>(out var audio) && gateChime != null) audio.PlaySFX(gateChime, 0.9f);
            if (ServiceLocator.TryGet<ISaveService>(out var save))
            {
                save.Data.lastLoginTicks = System.DateTime.UtcNow.Ticks;
                await save.SaveAsync();
            }
            PlayerPrefs.SetString("desidrift_pending_track", TrackId);
            PlayerPrefs.Save();
            var stateMachine = FindObjectOfType<GameStateMachine>();
            if (stateMachine != null) await stateMachine.ChangeStateAsync(GameState.PreRace);
            else await SceneLoader.LoadSceneAsync("PreRace");
            IsLoading = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, triggerRadius);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 3f, new Vector3(6f, 6f, 0.5f));
        }
    }
}
