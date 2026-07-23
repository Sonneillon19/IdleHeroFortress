using System.Collections.Generic;
using IdleHeroFortress.Loot;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootResolvedEvent
    {
        public LootTable Table { get; }
        public LootContext Context { get; }
        public IReadOnlyList<LootResult> Results { get; }

        public LootResolvedEvent(LootTable table, LootContext context, IReadOnlyList<LootResult> results)
        {
            Table = table;
            Context = context;
            Results = results;
        }
    }
}
