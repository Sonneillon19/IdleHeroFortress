using IdleHeroFortress.Army;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct ArmyChangedEvent
    {
        public readonly ArmyData ActiveArmy;
        public readonly string Reason;

        public ArmyChangedEvent(ArmyData activeArmy, string reason)
        {
            ActiveArmy = activeArmy;
            Reason = string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason;
        }
    }
}
