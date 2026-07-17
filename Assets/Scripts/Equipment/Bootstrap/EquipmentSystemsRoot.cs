using UnityEngine;

namespace IdleHeroFortress.Equipment.Bootstrap
{
    /// <summary>
    /// Persistent root for the global equipment services.
    /// Keeps InventoryService, EquipmentService and temporary QA helpers alive
    /// when the Bootstrap scene loads the gameplay scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentSystemsRoot : MonoBehaviour
    {
        public static EquipmentSystemsRoot Instance { get; private set; }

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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnApplicationQuit()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
