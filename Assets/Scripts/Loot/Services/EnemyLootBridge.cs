using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    public sealed class EnemyLootBridge : MonoBehaviour
    {
        [Header("Behavior")]
        [SerializeField, Min(0f)] private float baseLuckMultiplier = 1f;
        [SerializeField] private bool ignoreOfflineSimulation = true;
        [SerializeField] private bool logGrantedLoot;

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDefeatedEvent>(OnEnemyDefeated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDefeatedEvent>(OnEnemyDefeated);
        }

        private void OnEnemyDefeated(EnemyDefeatedEvent eventData)
        {
            if (eventData.EnemyDefinition == null ||
                eventData.EnemyDefinition.LootTable == null)
            {
                return;
            }

            if (ignoreOfflineSimulation &&
                eventData.Encounter?.Context?.OfflineSimulation == true)
            {
                return;
            }

            if (LootService.Instance == null || LootGrantService.Instance == null)
            {
                Debug.LogWarning(
                    "[EnemyLootBridge] Loot services are not ready. Enemy loot was skipped.",
                    this);
                return;
            }

            LootContext context = LootContextBuilder.FromEnemyDefeat(
                eventData.EnemyDefinition,
                eventData.Encounter,
                eventData.DefeatSequence,
                baseLuckMultiplier);

            LootGrantBatchReport report = LootService.Instance.ResolveAndGrant(
                eventData.EnemyDefinition.LootTable,
                context,
                SaveManager.Instance?.CurrentSave);

            if (logGrantedLoot && report != null)
            {
                Debug.Log(
                    $"[EnemyLootBridge] {eventData.EnemyDefinition.DisplayName}: " +
                    $"success={report.SuccessfulResultCount}, " +
                    $"partial={report.PartialResultCount}, failed={report.FailedResultCount}.",
                    this);
            }
        }
    }
}
