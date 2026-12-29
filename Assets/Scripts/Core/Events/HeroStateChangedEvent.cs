namespace IdleHeroFortress.Core.Events
{
    public enum HeroStateChangeReason
    {
        Unknown = 0,
        Level = 1,
        Equipment = 2,
        Army = 3,
        ManualRefresh = 4,
        FullRefresh = 5,
        Reward = 6
    }

    /// <summary>
    /// Unified notification that a hero-derived state may need to be refreshed.
    /// An empty HeroId means that every interested hero should refresh.
    /// Existing specific events remain valid and are bridged into this event.
    /// </summary>
    public readonly struct HeroStateChangedEvent
    {
        public readonly string HeroId;
        public readonly HeroStateChangeReason Reason;
        public readonly string Detail;

        public bool AffectsAllHeroes => string.IsNullOrWhiteSpace(HeroId);

        public HeroStateChangedEvent(
            string heroId,
            HeroStateChangeReason reason,
            string detail = null)
        {
            HeroId = heroId ?? string.Empty;
            Reason = reason;
            Detail = string.IsNullOrWhiteSpace(detail) ? reason.ToString() : detail;
        }
    }
}
