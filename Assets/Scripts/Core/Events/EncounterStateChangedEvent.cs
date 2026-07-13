using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterStateChangedEvent
    {
        public readonly EncounterRuntime Encounter;
        public readonly EncounterState PreviousState;
        public readonly EncounterState CurrentState;

        public EncounterStateChangedEvent(
            EncounterRuntime encounter,
            EncounterState previousState,
            EncounterState currentState)
        {
            Encounter = encounter;
            PreviousState = previousState;
            CurrentState = currentState;
        }
    }
}
