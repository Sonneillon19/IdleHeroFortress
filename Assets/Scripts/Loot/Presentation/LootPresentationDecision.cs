namespace IdleHeroFortress.Loot.Presentation
{
    public readonly struct LootPresentationDecision
    {
        public LootPresentationMode Mode { get; }
        public LootPresentationPriority Priority { get; }
        public bool AutoClose { get; }
        public float AutoCloseDelay { get; }

        public LootPresentationDecision(
            LootPresentationMode mode,
            LootPresentationPriority priority,
            bool autoClose = false,
            float autoCloseDelay = 0f)
        {
            Mode = mode;
            Priority = priority;
            AutoClose = autoClose;
            AutoCloseDelay = autoCloseDelay;
        }
    }
}
