using IdleHeroFortress.Loot;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootGrantedEvent
    {
        public LootContext Context { get; }
        public LootGrantResult GrantResult { get; }

        public LootGrantedEvent(LootContext context, LootGrantResult grantResult)
        {
            Context = context;
            GrantResult = grantResult;
        }
    }
}
