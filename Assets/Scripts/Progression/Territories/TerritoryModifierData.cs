using System;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    [Serializable]
    public sealed class TerritoryModifierData
    {
        public TerritoryModifierType ModifierType;
        [Min(0f)] public float Multiplier = 1f;
    }
}
