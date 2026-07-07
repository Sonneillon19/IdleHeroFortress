using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct ResourceChangedEvent
    {
        public readonly ResourceType ResourceType;
        public readonly int PreviousAmount;
        public readonly int NewAmount;
        public readonly int Difference;

        public ResourceChangedEvent(ResourceType resourceType, int previousAmount, int newAmount)
        {
            ResourceType = resourceType;
            PreviousAmount = previousAmount;
            NewAmount = newAmount;
            Difference = newAmount - previousAmount;
        }
    }
}
