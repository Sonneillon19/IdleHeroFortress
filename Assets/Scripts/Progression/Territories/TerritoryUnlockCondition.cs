using System;
using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    [Serializable]
    public sealed class TerritoryUnlockCondition
    {
        public TerritoryUnlockConditionType ConditionType;

        [Tooltip("Territory id, hero id, mission id or progress flag depending on Condition Type.")]
        public string TargetId;

        [Min(0)] public int RequiredAmount = 1;

        [Tooltip("Used only by Resource Amount conditions.")]
        public ResourceType ResourceType;
    }
}
