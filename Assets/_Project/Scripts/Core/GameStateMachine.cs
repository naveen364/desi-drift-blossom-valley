using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesiDrift.Core
{
    public enum GameState { Boot, MainMenu, CareerMap, Garage, PreRace, Race, Results, Rewards }

    public class GameStateMachine : MonoBehaviour
    {
        public GameState CurrentState { get; private set; } = GameState.Boot;
        public event Action<GameState, GameState> OnStateChanged;

        private readonly Dictionary<GameState, string> _sceneForState = new Dictionary<GameState, string>
        {
            { GameState.Boot, "Boot" },
            { GameState.MainMenu, "MainMenu" },
            { GameState.CareerMap, "CareerMap" },
            { GameState.Garage, "Garage" },
            { GameState.PreRace, "PreRace" },
            { GameState.Race, "Race" },
            { GameState.Results, "Results" },
            { GameState.Rewards, "Results" }
        };

        private bool _isTransitioning;

        public bool CanTransitionTo(GameState target)
        {
            if (_isTransitioning) return false;
            if (target == CurrentState && target != GameState.Rewards) return false;
            return true;
        }

        public async Task ChangeStateAsync(GameState newState)
        {
            if (!CanTransitionTo(newState)) return;
            _isTransitioning = true;
            var previous = CurrentState;
            CurrentState = newState;
            OnStateChanged?.Invoke(previous, newState);
            EventBus.Publish(new GameStateChangedEvent(previous, newState));
            Debug.Log($"[State] {previous} -> {newState}");

            if (_sceneForState.TryGetValue(newState, out var sceneName))
            {
                bool needsLoad = newState != GameState.Rewards && SceneManager.GetActiveScene().name != sceneName;
                if (needsLoad) await SceneLoader.LoadSceneAsync(sceneName);
            }
            _isTransitioning = false;
        }

        public void ChangeState(GameState newState) { _ = ChangeStateAsync(newState); }
    }
}
