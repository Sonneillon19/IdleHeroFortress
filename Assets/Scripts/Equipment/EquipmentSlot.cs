namespace IdleHeroFortress.Equipment
{
    /// <summary>
    /// Stable equipment slot identifiers.
    /// Explicit numeric values protect persisted saves if the enum grows later.
    /// </summary>
    public enum EquipmentSlot
    {
        None = 0,
        Weapon = 10,
        Helmet = 20,
        Armor = 30,
        Gloves = 40,
        Boots = 50,
        Accessory = 60
    }
}
