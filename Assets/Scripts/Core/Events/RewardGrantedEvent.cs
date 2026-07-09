using IdleHeroFortress.Economy.Rewards;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct RewardGrantedEvent
    {
        public readonly RewardBundle Bundle;
        public readonly string Source;
        public readonly int Multiplier;

        public RewardGrantedEvent(RewardBundle bundle, string source, int multiplier)
        {
            Bundle = bundle;
            Source = string.IsNullOrWhiteSpace(source) ? "Unknown" : source;
            Multiplier = multiplier < 1 ? 1 : multiplier;
        }
    }
}
