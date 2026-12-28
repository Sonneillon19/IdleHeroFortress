using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Progression.Meta
{
    [CreateAssetMenu(fileName = "NewTerritoryMetaNode", menuName = "Idle Hero Fortress/Meta Progression/Territory Node")]
    public sealed class TerritoryMetaNodeDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string NodeId;
        public string DisplayName;
        [TextArea(2, 5)] public string Description;
        public Sprite Icon;
        public MetaNodeCategory Category = MetaNodeCategory.Combat;

        [Header("Progression")]
        [Min(1)] public int MaxLevel = 10;
        [Min(0)] public long BaseCost = 1;
        [Min(1f)] public float CostGrowth = 1.65f;

        [Header("Modifier")]
        public MetaModifierType ModifierType = MetaModifierType.HeroDamageMultiplier;
        [Tooltip("Multiplier contributed by each level. Examples: 1.05 = +5%; 0.97 = -3%.")]
        [Min(0.01f)] public float MultiplierPerLevel = 1.05f;

        [Header("Graph")]
        public List<MetaNodePrerequisite> Prerequisites = new();
        public Vector2 GraphPosition;

        public long GetCostForLevel(int currentLevel)
        {
            int safeLevel = Mathf.Clamp(currentLevel, 0, Mathf.Max(1, MaxLevel));
            if (safeLevel >= MaxLevel)
                return 0L;

            double raw = Math.Max(0L, BaseCost) * Math.Pow(Math.Max(1f, CostGrowth), safeLevel);
            return raw >= long.MaxValue ? long.MaxValue : Math.Max(1L, (long)Math.Ceiling(raw));
        }

        public long GetBatchCost(int currentLevel, int quantity)
        {
            int count = UpgradeBatch.Count(currentLevel, MaxLevel, quantity);
            return UpgradeBatch.Total(currentLevel, count, GetCostForLevel);
        }

        public float GetMultiplierAtLevel(int level)
        {
            int safeLevel = Mathf.Clamp(level, 0, Mathf.Max(1, MaxLevel));
            return Mathf.Pow(Mathf.Max(0.01f, MultiplierPerLevel), safeLevel);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            NodeId = NodeId?.Trim();
            MaxLevel = Mathf.Max(1, MaxLevel);
            BaseCost = Math.Max(0L, BaseCost);
            CostGrowth = Mathf.Max(1f, CostGrowth);
            MultiplierPerLevel = Mathf.Max(0.01f, MultiplierPerLevel);
            Prerequisites ??= new List<MetaNodePrerequisite>();
        }
#endif
    }
}
