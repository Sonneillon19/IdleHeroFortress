using System;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    [Serializable]
    public sealed class LootEntry
    {
        [SerializeField] private LootDefinition lootDefinition;
        [Min(0f)]
        [SerializeField] private float weight = 1f;
        [Range(0f, 1f)]
        [SerializeField] private float dropChance = 1f;
        [Min(1)]
        [SerializeField] private int minimumAmount = 1;
        [Min(1)]
        [SerializeField] private int maximumAmount = 1;
        [Min(0)]
        [SerializeField] private int minimumWave;
        [SerializeField] private bool bossOnly;
        [SerializeField] private bool guaranteeFirstVictory;

        public LootDefinition LootDefinition => lootDefinition;
        public float Weight => Mathf.Max(0f, weight);
        public float DropChance => Mathf.Clamp01(dropChance);
        public int MinimumAmount => Mathf.Max(1, minimumAmount);
        public int MaximumAmount => Mathf.Max(MinimumAmount, maximumAmount);
        public int MinimumWave => Mathf.Max(0, minimumWave);
        public bool BossOnly => bossOnly;
        internal bool GuaranteeFirstVictory => guaranteeFirstVictory && bossOnly && lootDefinition?.LootType == LootType.Equipment;

        public bool IsEligible(LootContext context)
        {
            if (lootDefinition == null || !lootDefinition.IsValid || context == null)
                return false;

            if (context.WaveIndex < MinimumWave)
                return false;

            if (bossOnly && !context.IsBoss)
                return false;

            return true;
        }
    }
}
