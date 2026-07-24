namespace IdleHeroFortress.Equipment.Runtime
{
    public sealed class EquipmentAffixRoll
    {
        public string AffixId { get; }
        public EquipmentStatType StatType { get; }
        public float Value { get; }

        public EquipmentAffixRoll(string affixId, EquipmentStatType statType, float value)
        {
            AffixId = affixId?.Trim();
            StatType = statType;
            Value = value;
        }
    }
}
