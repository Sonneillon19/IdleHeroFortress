using System;
using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    [Serializable]
    public sealed class TerritoryResourceDropData
    {
        public ResourceType ResourceType;
        [Min(0)] public int MinAmount = 1;
        [Min(0)] public int MaxAmount = 1;
        [Range(0f, 1f)] public float DropChance = 1f;
    }
}
