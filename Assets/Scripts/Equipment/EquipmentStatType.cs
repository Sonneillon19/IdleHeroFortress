namespace IdleHeroFortress.Equipment
{
    /// <summary>
    /// Stats that equipment can modify during the Equipment Core phase.
    /// New stat types must receive new explicit values and must never reorder old values.
    /// </summary>
    public enum EquipmentStatType
    {
        None = 0,
        HealthFlat = 10,
        DamageFlat = 20,
        AttackCooldownPercent = 30,
        AttackRangeFlat = 40
    }
}
