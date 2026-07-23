using IdleHeroFortress.Loot;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootGrantFailedEvent
    {
        public LootContext Context { get; }
        public LootGrantResult GrantResult { get; }

        public LootGrantFailedEvent(LootContext context, LootGrantResult grantResult)
        {
            Context = context;
            GrantResult = grantResult;
        }
    }
}
