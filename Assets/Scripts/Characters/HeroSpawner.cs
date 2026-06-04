using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    /// <summary>
    /// Handles basic hero spawning into available board slots.
    /// </summary>
    public sealed class HeroSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HeroBoardManager boardManager;

        [Header("Hero Prefab")]
        [SerializeField] private GameObject heroPrefab;

        [Header("Debug")]
        [SerializeField] private bool spawnOnStart = true;

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnHero();
            }
        }

        public void SpawnHero()
        {
            if (boardManager == null)
            {
                Debug.LogError("[HeroSpawner] BoardManager is missing.");
                return;
            }

            if (heroPrefab == null)
            {
                Debug.LogError("[HeroSpawner] Hero prefab is missing.");
                return;
            }

            BoardSlot slot = boardManager.GetFirstAvailableSlot();

            if (slot == null)
            {
                Debug.LogWarning("[HeroSpawner] No available board slots.");
                return;
            }

            GameObject hero = Instantiate(heroPrefab);
            slot.PlaceHero(hero);

            EventBus.Publish(new HeroSpawnedEvent("hero_test", hero));

            Debug.Log($"[HeroSpawner] Hero spawned in slot {slot.Column}, {slot.Row}");
        }
    }
}