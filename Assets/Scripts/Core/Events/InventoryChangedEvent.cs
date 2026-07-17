namespace IdleHeroFortress.Core.Events
{
    public readonly struct InventoryChangedEvent
    {
        public readonly string InstanceId;
        public readonly string Reason;
        public readonly int InventoryCount;

        public InventoryChangedEvent(string instanceId, string reason, int inventoryCount)
        {
            InstanceId = instanceId ?? string.Empty;
            Reason = string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason;
            InventoryCount = inventoryCount < 0 ? 0 : inventoryCount;
        }
    }
}
