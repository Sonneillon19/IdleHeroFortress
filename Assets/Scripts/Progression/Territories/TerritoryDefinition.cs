using System.Collections.Generic;
using IdleHeroFortress.Enemies;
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

        [Header("Infinite Wave Rules")]
        [Min(2)] public int BossInterval = 100;
        [Min(1)] public int BaseEnemiesPerWave = 3;
        [Min(1)] public int MaxEnemiesPerWave = 50;
        [Min(1)] public int EnemiesIncreaseEveryWaves = 2;

        [Header("Boss Encounter Rules")]
        [Min(1f)] public float BossTimeLimitSeconds = 30f;
        [Min(1)] public int FarmVictoriesBeforeBossRetry = 5;

        [Header("Enemy Pools")]
        public List<EnemyDefinition> NormalEnemies = new();
        public List<EnemyDefinition> EliteEnemies = new();
        public List<EnemyDefinition> Bosses = new();

        [Header("Resource Drops")]
        [Min(1)] public int NormalRewardRolls = 1;
        [Min(1)] public int BossRewardRolls = 3;
        public List<TerritoryResourceDropData> ResourceDrops = new();

        [Header("Difficulty Modifiers")]
        public List<TerritoryModifierData> Modifiers = new();

        [Header("Presentation - Reserved")]
        public Sprite Background;
        public AudioClip Music;

        public bool IsBossWave(int waveNumber)
        {
            int safeWave = Mathf.Max(1, waveNumber);
            int safeInterval = Mathf.Max(2, BossInterval);
            return safeWave % safeInterval == 0;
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
