using IdleHeroFortress.Equipment;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EquipmentChangedEvent
    {
        public readonly string HeroId;
        public readonly EquipmentSlot Slot;
        public readonly string PreviousInstanceId;
        public readonly string CurrentInstanceId;
        public readonly string Reason;

        public EquipmentChangedEvent(
            string heroId,
            EquipmentSlot slot,
            string previousInstanceId,
            string currentInstanceId,
            string reason)
        {
            HeroId = heroId ?? string.Empty;
            Slot = slot;
            PreviousInstanceId = previousInstanceId ?? string.Empty;
            CurrentInstanceId = currentInstanceId ?? string.Empty;
            Reason = string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason;
        }
    }
}
