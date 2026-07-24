using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Rarity;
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

            InventoryService inventory = InventoryService.Instance;
            if (inventory == null)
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

            EquipmentDefinition equipmentDefinition = result.Definition.EquipmentDefinition;
            EquipmentRarityProfile rarityProfile = result.Definition.EquipmentRarityProfile;

            for (int index = 0; index < result.Amount; index++)
            {
                int itemSeed = EquipmentAffixGenerator.CombineSeed(
                    baseSeed,
                    result.Definition.LootId,
                    (result.RollIndex * 1000) + index);

                int raritySeed = EquipmentAffixGenerator.CombineSeed(itemSeed, "Rarity", index);
                int affixSeed = EquipmentAffixGenerator.CombineSeed(itemSeed, "Affixes", index);

                EquipmentRarity rarity = rarityProfile != null
                    ? rarityProfile.Roll(inventory.RarityRuleSet, raritySeed, equipmentDefinition.BaseRarity)
                    : equipmentDefinition.BaseRarity;

                EquipmentInstance instance = inventory.Grant(
                    equipmentDefinition,
                    reason,
                    affixSeed,
                    rarity);

                if (instance == null)
                    continue;

                granted++;
                EventBus.Publish(new EquipmentLootInstanceGrantedEvent(
                    context,
                    result,
                    equipmentDefinition,
                    instance));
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
