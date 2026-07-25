using IdleHeroFortress.Loot;
using IdleHeroFortress.Loot.Presentation;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootPresentationEvaluatedEvent
    {
        public string DisplayName { get; }
        public LootType LootType { get; }
        public string Detail { get; }
        public LootPresentationMode Mode { get; }
        public LootPresentationPriority Priority { get; }
        public bool WasDispatched { get; }

        public LootPresentationEvaluatedEvent(
            string displayName,
            LootType lootType,
            string detail,
            LootPresentationMode mode,
            LootPresentationPriority priority,
            bool wasDispatched)
        {
            DisplayName = displayName ?? string.Empty;
            LootType = lootType;
            Detail = detail ?? string.Empty;
            Mode = mode;
            Priority = priority;
            WasDispatched = wasDispatched;
        }
    }
}
