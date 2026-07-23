namespace IdleHeroFortress.Loot
{
    /// <summary>
    /// Extension point used by LootGrantService to route a LootResult to its destination system.
    /// Future systems such as hero shards, materials, keys and event currencies can register a handler
    /// without modifying the resolver or the loot table domain.
    /// </summary>
    public interface ILootGrantHandler
    {
        bool CanHandle(LootDefinition definition);
        LootGrantResult Grant(LootResult result, LootContext context);
    }
}
