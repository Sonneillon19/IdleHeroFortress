using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    public sealed class EnemyDefeatEventPublisher : MonoBehaviour
    {
        [SerializeField] private bool logMissingDefinition;

        private int defeatSequence;

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            defeatSequence = 0;
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            if (eventData.EnemyObject == null)
                return;

            if (eventData.EnemyObject.GetComponent<DeveloperSpawnedEnemyMarker>() != null)
                return;

            EnemyDefinitionApplier applier =
                eventData.EnemyObject.GetComponent<EnemyDefinitionApplier>();
            EnemyDefinition definition = applier != null
                ? applier.CurrentDefinition
                : null;

            if (definition == null && logMissingDefinition)
            {
                Debug.LogWarning(
                    $"[EnemyDefeatEventPublisher] '{eventData.EnemyObject.name}' has no applied EnemyDefinition.",
                    eventData.EnemyObject);
            }

            EncounterRuntime encounter = EncounterDirector.Instance?.CurrentEncounter;
            EventBus.Publish(new EnemyDefeatedEvent(
                eventData.EnemyObject,
                definition,
                encounter,
                defeatSequence++));
        }
    }
}
