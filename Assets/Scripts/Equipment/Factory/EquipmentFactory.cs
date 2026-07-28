using System;
using IdleHeroFortress.Equipment.Rarity;
using IdleHeroFortress.Equipment.Runtime;

namespace IdleHeroFortress.Equipment.Factory
{
    /// <summary>Centralized construction point for valid equipment instances.</summary>
    public sealed class EquipmentFactory
    {
        private readonly EquipmentRarityRuleSet rarityRules;

        public EquipmentFactory(EquipmentRarityRuleSet rarityRules)
        {
            this.rarityRules = rarityRules;
        }

        public EquipmentInstance Create(
            EquipmentDefinition definition,
            EquipmentRarity? rarityOverride = null,
            int initialLevel = 1,
            int? affixSeed = null)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            EquipmentInstance generated = EquipmentInstance.CreateNew(
                definition,
                rarityRules,
                affixSeed,
                rarityOverride);

            if (initialLevel <= 1)
                return generated;

            return new EquipmentInstance(
                generated.InstanceId,
                generated.DefinitionId,
                Math.Min(definition.MaxLevel, Math.Max(1, initialLevel)),
                generated.Rarity,
                generated.IsLocked,
                generated.Affixes);
        }
    }
}
