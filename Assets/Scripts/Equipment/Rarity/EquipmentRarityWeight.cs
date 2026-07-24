using System;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    [Serializable]
    public sealed class EquipmentRarityWeight
    {
        [SerializeField] private EquipmentRarity rarity = EquipmentRarity.Common;
        [Min(0f)] [SerializeField] private float weight = 1f;

        public EquipmentRarity Rarity => rarity;
        public float Weight => Mathf.Max(0f, weight);
        public bool IsValid => Weight > 0f;
    }
}
