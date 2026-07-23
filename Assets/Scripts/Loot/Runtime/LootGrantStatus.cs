namespace IdleHeroFortress.Loot
{
    public enum LootGrantStatus
    {
        Success = 0,
        PartialSuccess = 10,
        InvalidResult = 20,
        MissingDependency = 30,
        UnsupportedLootType = 40,
        HandlerRejected = 50,
        Exception = 100
    }
}
