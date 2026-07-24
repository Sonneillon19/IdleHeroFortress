using IdleHeroFortress.Loot.Presentation;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct LootPresentationEnqueuedEvent
    {
        public LootPresentationRequest Request { get; }
        public int QueueCount { get; }

        public LootPresentationEnqueuedEvent(LootPresentationRequest request, int queueCount)
        {
            Request = request;
            QueueCount = queueCount;
        }
    }

    public readonly struct LootPresentationStartedEvent
    {
        public LootPresentationRequest Request { get; }
        public int RemainingQueueCount { get; }

        public LootPresentationStartedEvent(LootPresentationRequest request, int remainingQueueCount)
        {
            Request = request;
            RemainingQueueCount = remainingQueueCount;
        }
    }

    public readonly struct LootPresentationCompletedEvent
    {
        public LootPresentationRequest Request { get; }
        public int RemainingQueueCount { get; }

        public LootPresentationCompletedEvent(LootPresentationRequest request, int remainingQueueCount)
        {
            Request = request;
            RemainingQueueCount = remainingQueueCount;
        }
    }
}
