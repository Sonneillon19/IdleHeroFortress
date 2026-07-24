using System;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Affixes
{
    [Serializable]
    public sealed class EquipmentAffixPoolEntry
    {
        [SerializeField] private EquipmentAffixDefinition definition;
        [Min(0f)]
        [SerializeField] private float weight = 1f;

        public EquipmentAffixDefinition Definition => definition;
        public float Weight => Mathf.Max(0f, weight);
        public bool IsValid => definition != null && definition.IsValid && Weight > 0f;
    }
}
