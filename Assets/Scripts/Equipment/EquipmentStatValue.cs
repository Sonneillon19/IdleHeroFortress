using System;
using UnityEngine;

namespace IdleHeroFortress.Equipment
{
    [Serializable]
    public sealed class EquipmentStatValue
    {
        [SerializeField] private EquipmentStatType statType = EquipmentStatType.None;
        [SerializeField] private float value;

        public EquipmentStatType StatType => statType;
        public float Value => value;
    }
}
