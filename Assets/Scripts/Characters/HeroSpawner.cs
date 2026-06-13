using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Characters;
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

        private void SpawnHero(HeroDefinition definition)
        {
            if (boardManager == null)
            {
                Debug.LogError("[HeroSpawner] BoardManager is missing.");
                return;
            }

            if (definition.HeroPrefab == null)
            {
                Debug.LogError($"[HeroSpawner] Hero prefab is missing for {definition.HeroName}.");
                return;
            }

            HeroFormationRow preferredRow = GetPreferredRow(definition);
            BoardSlot slot = boardManager.GetBestAvailableSlot(preferredRow);

            if (slot == null)
            {
                Debug.LogWarning("[HeroSpawner] No available board slots.");
                return;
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
        }
        private HeroFormationRow GetPreferredRow(HeroDefinition heroDefinition)
        {
            if (heroDefinition == null)
                return HeroFormationRow.Any;

            switch (heroDefinition.HeroId)
            {
                case "Knight":
                    return HeroFormationRow.Front;

                case "Archer":
                    return HeroFormationRow.Back;

                case "Priest":
                    return HeroFormationRow.Back;

                default:
                    return HeroFormationRow.Any;
            }
        }
    }
}