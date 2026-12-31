using System.Collections.Generic;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    [CreateAssetMenu(
        fileName = "NewTerritoryDefinition",
        menuName = "Idle Hero Fortress/Territories/Territory Definition"
    )]
    public sealed class TerritoryDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string TerritoryId;
        public string DisplayName;
        [TextArea(2, 5)] public string Description;
        public Sprite Icon;

        [Header("Availability")]
        public bool StartsUnlocked;
        public TerritoryUnlockCombinationMode UnlockCombination = TerritoryUnlockCombinationMode.All;
        public List<TerritoryUnlockCondition> UnlockConditions = new();

        [Header("Wave Rewards")]
        public WaveRewardTheme RewardTheme;
        public EquipmentDefinition WaveArmor;
        public EquipmentDefinition WaveWeapon;
        public MissionDefinition Wave100Mission;

        [Header("Infinite Wave Rules")]
        [Min(2)] public int BossInterval = 100;
        [Min(1)] public int BaseEnemiesPerWave = 3;
        [Min(1)] public int MaxEnemiesPerWave = 50;
        [Min(1)] public int EnemiesIncreaseEveryWaves = 2;

        [Header("Boss Encounter Rules")]
        [Min(1f)] public float BossTimeLimitSeconds = 30f;
        [Min(1)] public int FarmVictoriesBeforeBossRetry = 5;
        [Tooltip("Use the order of the Bosses list. Retries keep the same boss.")]
        public bool RotateBossesInOrder;
        [Min(0)] public int BossHealthPerRotation;
        [Range(0.1f, 1f)] public float FirstBossHealthMultiplier = 1f;
        [Min(0f)] public float BossHealthGrowthPerWave;
        [Min(0f)] public float BossHealthGrowthAfterWave100;

        [Header("Enemy Pools")]
        public List<EnemyDefinition> NormalEnemies = new();
        public List<EnemyDefinition> EliteEnemies = new();
        public List<EnemyDefinition> Bosses = new();

        [Header("Encounter Loot")]
        [Tooltip("Granted once after any victorious combat encounter in this territory. Boss victories can also receive the Boss Bonus Loot Table below.")]
        public LootTable EncounterLootTable;

        [Tooltip("Additional table granted only after a victorious boss encounter. It is composed with Encounter Loot Table rather than replacing it.")]
        public LootTable BossBonusLootTable;

        [Header("Legacy Resource Drops")]
        [Tooltip("Compatibility fallback. Used only when the applicable Loot Table fields above are empty.")]
        [Min(1)] public int NormalRewardRolls = 1;
        [Tooltip("Compatibility fallback. Used only when the applicable Loot Table fields above are empty.")]
        [Min(1)] public int BossRewardRolls = 3;
        [Tooltip("Compatibility fallback. New territories should use Loot Tables instead.")]
        public List<TerritoryResourceDropData> ResourceDrops = new();

        [Header("Difficulty Modifiers")]
        public List<TerritoryModifierData> Modifiers = new();

        [Header("Meta Progression")]
        public TerritoryMetaTreeDefinition LegacyTree;

        [Header("Presentation - Reserved")]
        public Sprite Background;
        public AudioClip Music;

        public bool IsBossWave(int waveNumber)
        {
            int safeWave = Mathf.Max(1, waveNumber);
            int safeInterval = Mathf.Max(2, BossInterval);
            return safeWave % safeInterval == 0;
        }

        internal int GetBossEncounterIndex(int waveNumber) =>
            Mathf.Max(0, waveNumber / Mathf.Max(2, BossInterval) - 1);

        internal float GetBossHealthCurve(int waveNumber)
        {
            if (waveNumber == BossInterval)
                return FirstBossHealthMultiplier;

            int earlyWaves = Mathf.Clamp(waveNumber - 40, 0, 60);
            int laterWaves = Mathf.Max(0, waveNumber - 100);
            return 1f + earlyWaves * BossHealthGrowthPerWave + laterWaves * BossHealthGrowthAfterWave100;
        }

        internal double GetBossRotationHealthBonus(int waveNumber)
        {
            if (!RotateBossesInOrder || Bosses == null || Bosses.Count == 0)
                return 0d;

            int completedRotations = GetBossEncounterIndex(waveNumber) / Bosses.Count;
            return (double)completedRotations * Mathf.Max(0, BossHealthPerRotation);
        }

        public int GetPreviousFarmableWave(int bossWave)
        {
            int candidate = Mathf.Max(1, bossWave - 1);

            while (candidate > 1 && IsBossWave(candidate))
                candidate--;

            return candidate;
        }

        public int CalculateEnemiesForWave(int waveNumber)
        {
            int safeWave = Mathf.Max(1, waveNumber);
            int safeInterval = Mathf.Max(1, EnemiesIncreaseEveryWaves);
            int extraEnemies = (safeWave - 1) / safeInterval;
            int total = Mathf.Max(1, BaseEnemiesPerWave) + extraEnemies;
            return Mathf.Min(total, Mathf.Max(1, MaxEnemiesPerWave));
        }

        public float GetModifier(TerritoryModifierType modifierType, float fallback = 1f)
        {
            if (Modifiers == null)
                return fallback;

            for (int i = 0; i < Modifiers.Count; i++)
            {
                TerritoryModifierData modifier = Modifiers[i];

                if (modifier != null && modifier.ModifierType == modifierType)
                    return Mathf.Max(0f, modifier.Multiplier);
            }

            return fallback;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            TerritoryId = TerritoryId?.Trim();
            BossInterval = Mathf.Max(2, BossInterval);
            BaseEnemiesPerWave = Mathf.Max(1, BaseEnemiesPerWave);
            MaxEnemiesPerWave = Mathf.Max(BaseEnemiesPerWave, MaxEnemiesPerWave);
            EnemiesIncreaseEveryWaves = Mathf.Max(1, EnemiesIncreaseEveryWaves);
            BossTimeLimitSeconds = Mathf.Max(1f, BossTimeLimitSeconds);
            FarmVictoriesBeforeBossRetry = Mathf.Max(1, FarmVictoriesBeforeBossRetry);
            NormalRewardRolls = Mathf.Max(1, NormalRewardRolls);
            BossRewardRolls = Mathf.Max(1, BossRewardRolls);
        }
#endif
    }
}
