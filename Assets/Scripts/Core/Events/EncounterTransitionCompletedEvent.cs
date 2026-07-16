using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Gameplay.Presentation;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterTransitionCompletedEvent
    {
        public EncounterRuntime Encounter { get; }
        public ExpeditionTransitionDirection Direction { get; }

        public EncounterTransitionCompletedEvent(
            EncounterRuntime encounter,
            ExpeditionTransitionDirection direction)
        {
            Encounter = encounter;
            Direction = direction;
        }
    }
}
