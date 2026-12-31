using System;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    [Serializable]
    public sealed class EncounterContext
    {
        [SerializeField] private string territoryId;
        [SerializeField] private int waveNumber;
        [SerializeField] private EncounterType encounterType;
        [SerializeField] private int deterministicSeed;
        [SerializeField] private int retryCount;
        [SerializeField] private bool offlineSimulation;

        [Header("Resolved Territory Modifiers")]
        [SerializeField] private float heroDamageMultiplier = 1f;
        [SerializeField] private float enemyHealthMultiplier = 1f;
        [SerializeField] private float enemyDefenseMultiplier = 1f;
        [SerializeField] private float bossHealthMultiplier = 1f;
        [SerializeField] private double bossRotationHealthBonus;
        [SerializeField] private float bossTimerMultiplier = 1f;
        [SerializeField] private float goldRewardMultiplier = 1f;
        [SerializeField] private float resourceDropMultiplier = 1f;

        public string TerritoryId => territoryId;
        public int WaveNumber => waveNumber;
        public EncounterType EncounterType => encounterType;
        public int DeterministicSeed => deterministicSeed;
        internal int BossLootCycle { get; set; }
        public int RetryCount => retryCount;
        public bool OfflineSimulation => offlineSimulation;

        public bool IsCombat => encounterType == EncounterType.NormalCombat ||
                                encounterType == EncounterType.EliteCombat ||
                                encounterType == EncounterType.BossCombat;
        public bool IsBoss => encounterType == EncounterType.BossCombat;
        public bool IsElite => encounterType == EncounterType.EliteCombat;

        public float HeroDamageMultiplier => heroDamageMultiplier;
        public float EnemyHealthMultiplier => enemyHealthMultiplier;
        public float EnemyDefenseMultiplier => enemyDefenseMultiplier;
        public float BossHealthMultiplier => bossHealthMultiplier;
        public double BossRotationHealthBonus => bossRotationHealthBonus;
        public float BossTimerMultiplier => bossTimerMultiplier;
        public float GoldRewardMultiplier => goldRewardMultiplier;
        public float ResourceDropMultiplier => resourceDropMultiplier;

        public EncounterContext(
            TerritoryDefinition territory,
            int wave,
            EncounterType type,
            int seed,
            int currentRetryCount = 0,
            bool isOfflineSimulation = false,
            TerritoryProgressData progressSnapshot = null)
        {
            territoryId = territory != null ? territory.TerritoryId : string.Empty;
            waveNumber = Mathf.Max(1, wave);
            encounterType = type;
            deterministicSeed = seed;
            retryCount = Mathf.Max(0, currentRetryCount);
            offlineSimulation = isOfflineSimulation;

            if (territory == null)
                return;

            if (IsBoss)
                bossRotationHealthBonus = territory.GetBossRotationHealthBonus(waveNumber);

            float ResolveModifier(MetaModifierType modifier, float multiplier) =>
                progressSnapshot == null
                    ? TerritoryRuntimeModifierResolver.Resolve(territory, modifier, multiplier)
                    : TerritoryRuntimeModifierResolver.ResolveSnapshot(territory, progressSnapshot, modifier, multiplier);

            heroDamageMultiplier = ResolveModifier(
                MetaModifierType.HeroDamageMultiplier,
                territory.GetModifier(TerritoryModifierType.HeroDamageMultiplier, 1f));
            enemyHealthMultiplier = ResolveModifier(
                MetaModifierType.EnemyHealthMultiplier,
                territory.GetModifier(TerritoryModifierType.EnemyHealthMultiplier, 1f));
            enemyDefenseMultiplier = territory.GetModifier(
                TerritoryModifierType.EnemyDefenseMultiplier,
                1f);
            bossHealthMultiplier = ResolveModifier(
                MetaModifierType.BossHealthMultiplier,
                territory.GetModifier(TerritoryModifierType.BossHealthMultiplier, 1f));
            if (IsBoss)
                bossHealthMultiplier *= territory.GetBossHealthCurve(waveNumber);
            bossTimerMultiplier = territory.GetModifier(
                TerritoryModifierType.BossTimerMultiplier,
                1f);
            goldRewardMultiplier = ResolveModifier(
                MetaModifierType.GoldRewardMultiplier,
                territory.GetModifier(TerritoryModifierType.GoldRewardMultiplier, 1f));
            resourceDropMultiplier = ResolveModifier(
                MetaModifierType.ResourceDropMultiplier,
                territory.GetModifier(TerritoryModifierType.ResourceDropMultiplier, 1f));
        }

        public EncounterContext CreateRetry()
        {
            EncounterContext retry = (EncounterContext)MemberwiseClone();
            retry.retryCount = retryCount + 1;
            return retry;
        }
    }
}
