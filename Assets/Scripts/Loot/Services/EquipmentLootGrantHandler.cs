using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Factory;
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
            EquipmentDefinition equipmentDefinition = result.Definition.EquipmentDefinition;

            for (int index = 0; index < result.Amount; index++)
            {
                var instance = CreateInstance(result, context, inventory.RarityRuleSet, index);
                bool accepted = result.FirstVictory
                    ? inventory.GrantFirstVictory(instance, reason)
                    : inventory.GrantInstance(instance, reason) != null;
                if (!accepted) continue;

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

        internal static EquipmentInstance CreateInstance(LootResult result, LootContext context,
            EquipmentRarityRuleSet rules, int index = 0)
        {
            int baseSeed = context?.Seed ?? EquipmentAffixGenerator.CombineSeed(17, context?.SourceId ?? "Unknown", result.RollIndex);
            int itemSeed = EquipmentAffixGenerator.CombineSeed(baseSeed, result.Definition.LootId, result.RollIndex * 1000 + index);
            var definition = result.Definition.EquipmentDefinition;
            var rarity = result.Definition.EquipmentRarityProfile?.Roll(rules,
                EquipmentAffixGenerator.CombineSeed(itemSeed, "Rarity", index), definition.BaseRarity) ?? definition.BaseRarity;
            int affixSeed = EquipmentAffixGenerator.CombineSeed(itemSeed, "Affixes", index);
            return new EquipmentFactory(rules).Create(definition, rarity, 1, affixSeed);
        }
    }
}
