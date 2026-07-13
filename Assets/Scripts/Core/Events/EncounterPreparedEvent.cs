using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterPreparedEvent
    {
        public readonly EncounterRuntime Encounter;

        public EncounterPreparedEvent(EncounterRuntime encounter)
        {
            Encounter = encounter;
        }
    }
}
