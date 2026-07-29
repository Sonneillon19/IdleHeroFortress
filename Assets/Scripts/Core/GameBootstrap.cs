using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Core
{
    /// <summary>
    /// Entry point for the game runtime.
    ///
    /// The Bootstrap scene owns this component and initializes all global
    /// systems before loading the gameplay scene.
    ///
    /// The complete Bootstrap hierarchy is preserved between scenes.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap instance;

        [Header("Bootstrap Settings")]
        [SerializeField] private bool loadGameplayOnStart = true;

        public static GameBootstrap Instance => instance;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(transform.root.gameObject);
                return;
            }

            instance = this;

            GameObject bootstrapRoot = transform.root.gameObject;
            DontDestroyOnLoad(bootstrapRoot);
        }

        private void Start()
        {
            if (instance != this)
            {
                return;
            }

            InitializeGame();
        }

        /// <summary>
        /// Initializes global systems and optionally loads the gameplay scene.
        /// </summary>
        private void InitializeGame()
        {
            Debug.Log("[GameBootstrap] Initializing game...");

            if (GameManager.Instance == null)
            {
                Debug.LogError(
                    "[GameBootstrap] GameManager is missing from Bootstrap scene.");
                return;
            }

            if (SceneLoader.Instance == null)
            {
                Debug.LogError(
                    "[GameBootstrap] SceneLoader is missing from Bootstrap scene.");
                return;
            }

            if (loadGameplayOnStart)
            {
                SceneLoader.Instance.LoadCombatTest();
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}