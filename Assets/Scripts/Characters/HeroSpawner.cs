using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HeroBoardManager boardManager;
        [SerializeField] private HeroDatabase heroDatabase;

        [Header("Debug")]
        [SerializeField] private bool spawnOnStart = false;

        internal HeroDatabase Database => heroDatabase;
        internal HeroBoardManager Board => boardManager;

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnRandomHero();
            }
        }

        public void SpawnRandomHero()
        {
            if (heroDatabase == null)
            {
                Debug.LogError("[HeroSpawner] HeroDatabase is missing.");
                return;
            }

            HeroDefinition definition = heroDatabase.GetRandomHero();

            if (definition == null)
            {
                Debug.LogError("[HeroSpawner] No hero definition available.");
                return;
            }

            SpawnHero(definition);
        }

        public void SpawnKnight()
        {
            SpawnHeroById("knight");
        }

        public void SpawnHeroById(string heroId)
        {
            if (heroDatabase == null)
            {
                Debug.LogError("[HeroSpawner] HeroDatabase is missing.");
                return;
            }

            HeroDefinition definition = heroDatabase.GetHeroById(heroId);

            if (definition == null)
                return;

            SpawnHero(definition);
        }

        public GameObject SpawnHeroByIdAtSlot(string heroId, BoardSlot slot)
        {
            if (heroDatabase == null)
            {
                Debug.LogError("[HeroSpawner] HeroDatabase is missing.");
                return null;
            }

            HeroDefinition definition = heroDatabase.GetHeroById(heroId);

            if (definition == null)
                return null;

            return SpawnHeroAtSlot(definition, slot);
        }

        private void SpawnHero(HeroDefinition definition)
        {
            if (boardManager == null)
            {
                Debug.LogError("[HeroSpawner] BoardManager is missing.");
                return;
            }

            BoardSlot slot = boardManager.GetFirstAvailableSlot();

            if (slot == null)
            {
                Debug.LogWarning("[HeroSpawner] No available board slots.");
                return;
            }

            SpawnHeroAtSlot(definition, slot);
        }

        public GameObject SpawnHeroAtSlot(HeroDefinition definition, BoardSlot slot)
        {
            if (definition == null)
            {
                Debug.LogError("[HeroSpawner] Hero definition is missing.");
                return null;
            }

            if (slot == null)
            {
                Debug.LogError("[HeroSpawner] Target slot is missing.");
                return null;
            }

            if (!slot.CanPlaceHero())
            {
                Debug.LogWarning($"[HeroSpawner] Slot {slot.Column}, {slot.Row} is already occupied.");
                return null;
            }

            if (definition.HeroPrefab == null)
            {
                Debug.LogError($"[HeroSpawner] Hero prefab is missing for {definition.HeroName}.");
                return null;
            }

            GameObject heroObject = Instantiate(definition.HeroPrefab);

            HeroUnit heroUnit = heroObject.GetComponent<HeroUnit>();

            if (heroUnit != null)
            {
                heroUnit.Initialize(definition);

                HeroVisualController visualController =
                    heroObject.GetComponent<HeroVisualController>();

                if (visualController != null)
                {
                    visualController.ApplyDefinition(definition);
                }
            }

            slot.PlaceHero(heroObject);

            EventBus.Publish(new HeroSpawnedEvent(definition.HeroId, heroObject));

            Debug.Log($"[HeroSpawner] Spawned {definition.HeroName} in slot {slot.Column}, {slot.Row}");
            return heroObject;
        }
    }
}
