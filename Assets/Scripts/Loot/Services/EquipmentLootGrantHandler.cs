using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;

namespace IdleHeroFortress.Loot
{
    public sealed class EquipmentLootGrantHandler : ILootGrantHandler
    {
        public bool CanHandle(LootDefinition definition)
        {
            return definition != null && definition.LootType == LootType.Equipment;
        }

        public LootGrantResult Grant(LootResult result, LootContext context)
        {
            if (result == null || !result.IsValid || result.Definition.EquipmentDefinition == null)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.InvalidResult,
                    "The equipment loot result or EquipmentDefinition is invalid.");
            }

            if (InventoryService.Instance == null)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.MissingDependency,
                    "InventoryService.Instance is not available.");
            }

            int granted = 0;
            string sourceId = context != null ? context.SourceId : "Unknown";
            string reason = $"Loot:{sourceId}:{result.SourceTableId}";
            int baseSeed = context?.Seed ?? EquipmentAffixGenerator.CombineSeed(
                17,
                sourceId,
                result.RollIndex);

            for (int index = 0; index < result.Amount; index++)
            {
                int itemSeed = EquipmentAffixGenerator.CombineSeed(
                    baseSeed,
                    result.Definition.LootId,
                    (result.RollIndex * 1000) + index);

                if (InventoryService.Instance.Grant(
                        result.Definition.EquipmentDefinition,
                        reason,
                        itemSeed) != null)
                {
                    granted++;
                }
            }

            if (granted == result.Amount)
                return LootGrantResult.Success(result, granted);

            if (granted > 0)
            {
                return new LootGrantResult(
                    result,
                    LootGrantStatus.PartialSuccess,
                    granted,
                    $"Granted {granted} of {result.Amount} requested equipment instances.");
            }

            return LootGrantResult.Failure(
                result,
                LootGrantStatus.HandlerRejected,
                "InventoryService rejected every equipment instance.");
        }
    }
}
