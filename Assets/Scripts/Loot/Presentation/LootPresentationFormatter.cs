using System.Collections.Generic;
using System.Text;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Loot.Presentation
{
    internal static class LootPresentationFormatter
    {
        public static string FormatEquipmentClassification(
            EquipmentDefinition definition,
            EquipmentInstance instance)
        {
            int affixCount = instance?.Affixes?.Count ?? 0;
            int score = 0;
            InventoryService inventory = InventoryService.Instance;
            if (inventory != null && definition != null && instance != null)
                score = inventory.GetEquipmentScore(instance.ToSaveData(), definition);

            string slot = definition != null ? definition.Slot.ToString() : "Equipment";
            string rarity = instance != null ? instance.Rarity.ToString() : "Unknown";
            string affixes = affixCount == 1 ? "1 Affix" : $"{affixCount} Affixes";
            return score > 0
                ? $"{slot} • {rarity} • {affixes} • Power {score}"
                : $"{slot} • {rarity} • {affixes}";
        }

        public static string FormatEquipmentDetails(EquipmentInstance instance)
        {
            if (instance?.Affixes == null || instance.Affixes.Count == 0)
                return "No random affixes";

            StringBuilder builder = new();
            foreach (EquipmentAffixRoll affix in instance.Affixes)
            {
                if (affix == null)
                    continue;

                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(FormatStat(affix.StatType, affix.Value));
            }

            return builder.Length > 0 ? builder.ToString() : "No random affixes";
        }

        private static string FormatStat(EquipmentStatType type, float value) => type switch
        {
            EquipmentStatType.HealthFlat => $"HP +{value:0.#}",
            EquipmentStatType.DamageFlat => $"DMG +{value:0.#}",
            EquipmentStatType.AttackCooldownPercent => $"Attack Speed +{value:0.#}%",
            EquipmentStatType.AttackRangeFlat => $"Range +{value:0.##}",
            _ => $"{type} +{value:0.##}"
        };
    }
}
