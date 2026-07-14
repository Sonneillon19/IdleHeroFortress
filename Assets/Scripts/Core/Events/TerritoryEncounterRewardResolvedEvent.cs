using IdleHeroFortress.Economy.Rewards;
using IdleHeroFortress.Gameplay.Encounters;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct TerritoryEncounterRewardResolvedEvent
    {
        public readonly EncounterRuntime Encounter;
        public readonly RewardBundle Bundle;

        public TerritoryEncounterRewardResolvedEvent(
            EncounterRuntime encounter,
            RewardBundle bundle)
        {
            Encounter = encounter;
            Bundle = bundle;
        }
    }
}
