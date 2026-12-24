namespace IdleHeroFortress.Equipment.Forge
{
    public enum ForgeFailureReason
    {
        None = 0,
        ServiceUnavailable = 1,
        InvalidInstance = 2,
        MissingDefinition = 3,
        MaximumLevelReached = 4,
        InsufficientGold = 5,
        InsufficientForgeDust = 6,
        ItemEquipped = 7,
        ItemLocked = 8,
        PersistenceFailed = 9,
        FeatureNotImplemented = 10,
        InvalidRecipe = 11,
        InvalidAffix = 12,
        NoAffixes = 13,
        InsufficientCopies = 14
    }
}
