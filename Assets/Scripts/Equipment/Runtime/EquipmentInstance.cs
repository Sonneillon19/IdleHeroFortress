using System;
using System.Collections.Generic;
using IdleHeroFortress.Save;
using IdleHeroFortress.Equipment.Rarity;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Runtime
{
    public sealed class EquipmentInstance
    {
        public string InstanceId { get; }
        public string DefinitionId { get; }
        public int Level { get; }
        public EquipmentRarity Rarity { get; }
        public bool IsLocked { get; }
        public int FusionRank { get; }
        public IReadOnlyList<EquipmentAffixRoll> Affixes { get; }

        public EquipmentInstance(
            string instanceId,
            string definitionId,
            int level,
            EquipmentRarity rarity,
            bool isLocked,
            IReadOnlyList<EquipmentAffixRoll> affixes = null, int fusionRank = 0)
        {
            InstanceId = instanceId?.Trim();
            DefinitionId = definitionId?.Trim();
            Level = Mathf.Max(1, level);
            Rarity = rarity;
            IsLocked = isLocked;
            FusionRank = Mathf.Clamp(fusionRank, 0, 5);
            Affixes = affixes != null
                ? new List<EquipmentAffixRoll>(affixes)
                : Array.Empty<EquipmentAffixRoll>();
        }

        public static EquipmentInstance CreateNew(EquipmentDefinition definition, EquipmentRarityRuleSet rarityRules, int? affixSeed = null, EquipmentRarity? rarityOverride = null)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrWhiteSpace(definition.EquipmentId))
                throw new InvalidOperationException("EquipmentDefinition must have a valid EquipmentId.");

            string instanceId = Guid.NewGuid().ToString("N");
            int seed = affixSeed ?? EquipmentAffixGenerator.CombineSeed(
                17,
                instanceId,
                0);

            EquipmentRarity rarity = rarityOverride ?? definition.BaseRarity;
            IReadOnlyList<EquipmentAffixRoll> affixes = EquipmentAffixGenerator.Generate(definition, rarity, rarityRules, seed);
            return new EquipmentInstance(
                instanceId,
                definition.EquipmentId,
                1,
                rarity,
                false,
                affixes);
        }

        public EquipmentInstanceData ToSaveData()
        {
            EquipmentInstanceData data = new()
            {
                InstanceId = InstanceId,
                DefinitionId = DefinitionId,
                Level = Level,
                Rarity = Rarity,
                IsLocked = IsLocked,
                FusionRank = FusionRank,
                Affixes = new List<EquipmentAffixData>()
            };

            foreach (EquipmentAffixRoll affix in Affixes)
            {
                if (affix == null)
                    continue;

                data.Affixes.Add(new EquipmentAffixData
                {
                    AffixId = affix.AffixId,
                    StatType = affix.StatType,
                    Value = affix.Value
                });
            }

            return data;
        }

        public static EquipmentInstance FromSaveData(EquipmentInstanceData data)
        {
            if (data == null || !data.IsValid)
                return null;

            List<EquipmentAffixRoll> affixes = new();
            if (data.Affixes != null)
            {
                foreach (EquipmentAffixData affix in data.Affixes)
                {
                    if (affix != null && affix.IsValid)
                        affixes.Add(new EquipmentAffixRoll(affix.AffixId, affix.StatType, affix.Value));
                }
            }

            return new EquipmentInstance(
                data.InstanceId,
                data.DefinitionId,
                data.Level,
                data.Rarity,
                data.IsLocked,
                affixes, data.FusionRank);
        }
    }
}
