using IdleHeroFortress.Loot;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootBatchGrantedEvent
    {
        public LootContext Context { get; }
        public LootGrantBatchReport Report { get; }

        public LootBatchGrantedEvent(LootContext context, LootGrantBatchReport report)
        {
            Context = context;
            Report = report;
        }
    }
}
