using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterResolvedEvent
    {
        public readonly EncounterRuntime Encounter;
        public readonly EncounterResult Result;

        public EncounterResolvedEvent(
            EncounterRuntime encounter,
            EncounterResult result)
        {
            Encounter = encounter;
            Result = result;
        }
    }
}
