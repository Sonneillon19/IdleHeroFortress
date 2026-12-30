using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Progression
{
    public static class FortressRatingCalculator
    {
        internal const int Version = 2;
        public const int WavesPerLevel = 10;
        private const int PointsPerLevel = 100;

        public static int ProfileLevel(SaveData save) =>
            1 + PlayerProfileData.RecordWaves(save) / WavesPerLevel;

        public static FortressRatingBreakdown Calculate(SaveData save)
        {
            var breakdown = new FortressRatingBreakdown();
            if (save == null) return breakdown;

            save.EnsureDefaults();
            breakdown.ProfileRating = ProfileLevel(save) * PointsPerLevel;
            var loadout = save.Equipment.GetHeroLoadout(PlayerProfileData.EquipmentOwner);
            var equipment = EquipmentService.Instance?.Database;
            var inventory = InventoryService.Instance;
            if (loadout == null || equipment == null || inventory == null) return breakdown;

            foreach (var slot in loadout.Slots)
            {
                var item = save.Equipment.GetInstance(slot.InstanceId);
                if (item == null) continue;
                var definition = equipment.GetById(item.DefinitionId);
                if (definition != null && slot.Slot == definition.Slot)
                    breakdown.EquipmentRating += inventory.GetEquipmentScore(item, definition);
            }
            return breakdown;
        }
    }
}
