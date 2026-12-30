using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct ResourceChangedEvent
    {
        public readonly ResourceType ResourceType;
        public readonly long PreviousAmount;
        public readonly long NewAmount;
        public readonly long Difference;

        public ResourceChangedEvent(ResourceType resourceType, long previousAmount, long newAmount)
        {
            ResourceType = resourceType;
            PreviousAmount = previousAmount;
            NewAmount = newAmount;
            Difference = newAmount - previousAmount;
        }
    }
}
