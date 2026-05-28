using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Central manager responsible for controlling the global game state.
    /// 
    /// The GameManager should coordinate high-level game flow only.
    /// It must not contain specific combat, economy, UI or hero logic.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameState initialState = GameState.Boot;

        public GameState CurrentState { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);

            CurrentState = initialState;
        }

        /// <summary>
        /// Changes the current game state and notifies listeners through the EventBus.
        /// </summary>
        /// <param name="newState">The new state the game should enter.</param>
        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState)
                return;

            GameState previousState = CurrentState;
            CurrentState = newState;

            EventBus.Publish(new GameStateChangedEvent(previousState, newState));
        }

        /// <summary>
        /// Pauses the game using the global game state.
        /// Time scale should be controlled by TimeManager later.
        /// </summary>
        public void PauseGame()
        {
            ChangeState(GameState.Paused);
        }

        /// <summary>
        /// Resumes the game from pause state.
        /// </summary>
        public void ResumeGame()
        {
            ChangeState(GameState.Gameplay);
        }

        /// <summary>
        /// Clears global references when the application closes.
        /// </summary>
        private void OnApplicationQuit()
        {
            EventBus.Clear();
            Instance = null;
        }
    }
}