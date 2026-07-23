using UnityEngine;

namespace IdleHeroFortress.Loot
{
    /// <summary>
    /// Persistent owner for the complete loot subsystem.
    /// Keeps LootService and development helpers alive between scenes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootSystemsRoot : MonoBehaviour
    {
        public static LootSystemsRoot Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (transform.parent != null)
                transform.SetParent(null);

            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
