using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterPresentationReadyEvent
    {
        public EncounterRuntime Encounter { get; }

        public EncounterPresentationReadyEvent(EncounterRuntime encounter)
        {
            Encounter = encounter;
        }
    }
}
