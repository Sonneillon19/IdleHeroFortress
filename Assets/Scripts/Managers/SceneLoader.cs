using IdleHeroFortress.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Centralized scene loading service.
    ///
    /// This manager is responsible for loading Unity scenes in a controlled way.
    /// Other systems should request scene changes through this class instead of
    /// calling SceneManager directly.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        private const string GameplaySceneName = "Gameplay_Main";
        private const string CombatTestSceneName = "Combat_Test";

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
        }

        /// <summary>
        /// Loads the main gameplay scene.
        /// </summary>
        public void LoadGameplay()
        {
            LoadScene(GameplaySceneName, GameState.Gameplay);
        }
        /// <summary>
        /// Loads test gameplay scene.
        /// </summary>
        public void LoadCombatTest()
        {
            LoadScene(CombatTestSceneName, GameState.Gameplay);
        }
        /// <summary>
        /// Loads a scene by name and updates the global game state.
        /// </summary>
        /// <param name="sceneName">The Unity scene name to load.</param>
        /// <param name="targetState">The game state that should be active after loading.</param>
        public void LoadScene(string sceneName, GameState targetState)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneLoader] Scene name is null or empty.");
                return;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeState(GameState.Loading);
            }

            SceneManager.LoadScene(sceneName);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeState(targetState);
            }
        }

        private void OnApplicationQuit()
        {
            Instance = null;
        }
    }
}