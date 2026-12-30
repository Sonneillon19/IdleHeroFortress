using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Economy.Rewards;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Territories;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public sealed class TerritoryEncounterRewardResolver : MonoBehaviour
    {
        [Header("Behavior")]
        [SerializeField] private bool grantNormalEncounterDrops = true;
        [SerializeField] private bool grantBossEncounterDrops = true;
        [SerializeField] private bool ignoreOfflineSimulation = true;

        [Header("Compatibility")]
        [Tooltip("Uses the previous ResourceDrops configuration only when no applicable Loot Table is assigned.")]
        [SerializeField] private bool allowLegacyResourceDropFallback = true;

        [Header("Debug")]
        [SerializeField] private bool logResolvedRewards;

        private readonly ConditionalWeakTable<EncounterRuntime, object> resolvedEncounters = new();

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);
        }

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            EncounterRuntime encounter = eventData.Encounter;

            if (encounter == null || eventData.Result == null ||
                eventData.Result.Outcome != EncounterOutcome.Victory)
            {
                return;
            }

            EncounterContext context = encounter.Context;

            if (context == null || !context.IsCombat)
                return;

            if (ignoreOfflineSimulation && context.OfflineSimulation)
                return;

            if (context.IsBoss && !grantBossEncounterDrops)
                return;

            if (!context.IsBoss && !grantNormalEncounterDrops)
                return;

            if (resolvedEncounters.TryGetValue(encounter, out _))
            {
                Debug.LogWarning(
                    $"[TerritoryEncounterRewardResolver] Duplicate resolution ignored: {encounter.RuntimeId}",
                    this);
                return;
            }
            resolvedEncounters.Add(encounter, this);

            TerritoryDefinition territory = TerritoryManager.Instance?.GetTerritory(context.TerritoryId);

            if (territory == null)
            {
                Debug.LogWarning(
                    $"[TerritoryEncounterRewardResolver] Territory not found: {context.TerritoryId}",
                    this);
                return;
            }

            int grantedTableCount = GrantLootTables(territory, encounter);

            // Migration rule: Loot Tables own the encounter reward whenever at least one
            // applicable table is configured. The old resource list is only a fallback,
            // never an additional grant, which prevents duplicate territory rewards.
            if (grantedTableCount == 0 && allowLegacyResourceDropFallback)
                GrantLegacyResourceDrops(territory, encounter);
        }

        private int GrantLootTables(TerritoryDefinition territory, EncounterRuntime encounter)
        {
            LootService lootService = LootService.Instance;
            int configuredTableCount = 0;

            if (territory.EncounterLootTable != null)
            {
                configuredTableCount++;
                GrantTable(
                    lootService,
                    territory.EncounterLootTable,
                    encounter,
                    "TerritoryCompletion");
            }

            if (encounter.Context.IsBoss && territory.BossBonusLootTable != null)
            {
                configuredTableCount++;
                GrantTable(
                    lootService,
                    territory.BossBonusLootTable,
                    encounter,
                    "BossBonus");
            }

            return configuredTableCount;
        }

        private void GrantTable(
            LootService lootService,
            LootTable table,
            EncounterRuntime encounter,
            string tableRole)
        {
            if (lootService == null)
            {
                Debug.LogError(
                    "[TerritoryEncounterRewardResolver] LootService.Instance is null. " +
                    "Configured encounter loot could not be granted.",
                    this);
                return;
            }

            LootContext lootContext = LootContextBuilder.FromEncounterCompletion(
                encounter,
                tableRole);
            LootGrantBatchReport report = lootService.ResolveAndGrant(table, lootContext);

            if (logResolvedRewards)
            {
                Debug.Log(
                    $"[TerritoryEncounterRewardResolver] {tableRole} resolved for " +
                    $"{encounter.RuntimeId}. Success={report.SuccessfulResultCount}, " +
                    $"Partial={report.PartialResultCount}, Failed={report.FailedResultCount}.",
                    this);
            }
        }

        private void GrantLegacyResourceDrops(
            TerritoryDefinition territory,
            EncounterRuntime encounter)
        {
            RewardBundle bundle = BuildLegacyRewardBundle(territory, encounter);

            if (bundle == null || !bundle.HasRewards)
                return;

            RewardSystem rewardSystem = RewardSystem.Instance;

            if (rewardSystem == null)
            {
                Debug.LogError(
                    "[TerritoryEncounterRewardResolver] RewardSystem.Instance is null.",
                    this);
                return;
            }

            string source = $"territory_encounter:{encounter.RuntimeId}";
            rewardSystem.ApplyRewardBundle(bundle, source);
            EventBus.Publish(new TerritoryEncounterRewardResolvedEvent(encounter, bundle));

            if (logResolvedRewards)
            {
                Debug.Log(
                    $"[TerritoryEncounterRewardResolver] Granted {bundle.Rewards.Count} legacy " +
                    $"reward entries for {encounter.RuntimeId}.",
                    this);
            }
        }

        internal static RewardBundle BuildLegacyRewardBundle(
            TerritoryDefinition territory,
            EncounterRuntime encounter)
        {
            if (territory.ResourceDrops == null || territory.ResourceDrops.Count == 0)
                return null;

            EncounterContext context = encounter.Context;
            int rollCount = context.IsBoss
                ? Mathf.Max(1, territory.BossRewardRolls)
                : Mathf.Max(1, territory.NormalRewardRolls);

            System.Random random = new(context.DeterministicSeed ^ 0x5F3759DF);
            Dictionary<ResourceType, int> totals = new();
            float dropMultiplier = Mathf.Max(0f, context.ResourceDropMultiplier);

            for (int roll = 0; roll < rollCount; roll++)
            {
                for (int i = 0; i < territory.ResourceDrops.Count; i++)
                {
                    TerritoryResourceDropData drop = territory.ResourceDrops[i];

                    if (drop == null)
                        continue;

                    float effectiveChance = Mathf.Clamp01(drop.DropChance * dropMultiplier);

                    if (random.NextDouble() > effectiveChance)
                        continue;

                    int min = Mathf.Max(0, Mathf.Min(drop.MinAmount, drop.MaxAmount));
                    int max = Mathf.Max(min, Mathf.Max(drop.MinAmount, drop.MaxAmount));
                    int amount = random.Next(min, max + 1);

                    if (amount <= 0)
                        continue;

                    totals.TryGetValue(drop.ResourceType, out int current);
                    totals[drop.ResourceType] = current + amount;
                }
            }

            RewardBundle bundle = new(
                encounter.RuntimeId,
                context.IsBoss ? "Boss Rewards" : "Territory Rewards");

            foreach (KeyValuePair<ResourceType, int> reward in totals)
            {
                bundle.AddReward(new RewardAmount(
                    RewardType.Resource,
                    reward.Key,
                    reward.Key.ToString(),
                    reward.Value));
            }

            return bundle;
        }
    }
}
