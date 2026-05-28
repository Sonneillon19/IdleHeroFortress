using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Core
{
    /// <summary>
    /// Entry point for the game runtime.
    ///
    /// The Bootstrap scene owns this component and uses it to initialize global
    /// systems before loading the main gameplay scene.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Bootstrap Settings")]
        [SerializeField] private bool loadGameplayOnStart = true;

        private void Start()
        {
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
                Debug.LogError("[GameBootstrap] GameManager is missing from Bootstrap scene.");
                return;
            }

            if (SceneLoader.Instance == null)
            {
                Debug.LogError("[GameBootstrap] SceneLoader is missing from Bootstrap scene.");
                return;
            }

            if (loadGameplayOnStart)
            {
                //SceneLoader.Instance.LoadGameplay();
                SceneLoader.Instance.LoadCombatTest();
            }
        }
    }
}