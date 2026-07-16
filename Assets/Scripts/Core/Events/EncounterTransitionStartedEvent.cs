using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Gameplay.Presentation;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterTransitionStartedEvent
    {
        public EncounterRuntime Encounter { get; }
        public ExpeditionTransitionDirection Direction { get; }
        public float Duration { get; }

        public EncounterTransitionStartedEvent(
            EncounterRuntime encounter,
            ExpeditionTransitionDirection direction,
            float duration)
        {
            Encounter = encounter;
            Direction = direction;
            Duration = duration;
        }
    }
}
