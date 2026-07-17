namespace IdleHeroFortress.Core.Events
{
    public readonly struct HeroEquipmentChangedEvent
    {
        public readonly string HeroId;
        public readonly string Reason;

        public HeroEquipmentChangedEvent(string heroId, string reason)
        {
            HeroId = heroId ?? string.Empty;
            Reason = string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason;
        }
    }
}
