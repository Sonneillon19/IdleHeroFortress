using System.Collections.Generic;
using System.Text;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.UI.Equipment
{
    internal static class EquipmentUIFormatter
    {
        public static string FormatStats(IReadOnlyList<EquipmentStatValue> stats)
        {
            if (stats == null || stats.Count == 0)
                return "No bonuses";

            StringBuilder builder = new();
            foreach (EquipmentStatValue stat in stats)
            {
                if (stat == null || stat.StatType == EquipmentStatType.None || stat.Value == 0f)
                    continue;

                if (builder.Length > 0)
                    builder.Append("  |  ");

                builder.Append(FormatStat(stat.StatType, stat.Value));
            }

            return builder.Length > 0 ? builder.ToString() : "No bonuses";
        }

        public static string FormatItemName(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            string displayName = definition != null && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName
                : item?.DefinitionId ?? "Unknown Equipment";

            int level = item != null ? System.Math.Max(1, item.Level) : 1;
            return $"{displayName}  Lv.{level}";
        }

        public static string FormatOwnership(string ownerHeroId, bool selectedHeroOwnsItem)
        {
            if (string.IsNullOrWhiteSpace(ownerHeroId))
                return string.Empty;

            return selectedHeroOwnsItem
                ? "Equipped by this hero"
                : $"Equipped by {ToDisplayName(ownerHeroId)}";
        }

        public static Color GetRarityColor(EquipmentRarity rarity)
        {
            return rarity switch
            {
                EquipmentRarity.Uncommon => new Color32(74, 201, 98, 255),
                EquipmentRarity.Rare => new Color32(74, 144, 226, 255),
                EquipmentRarity.Epic => new Color32(174, 92, 230, 255),
                EquipmentRarity.Legendary => new Color32(236, 164, 55, 255),
                EquipmentRarity.Mythic => new Color32(224, 72, 72, 255),
                _ => new Color32(220, 220, 220, 255)
            };
        }

        private static string FormatStat(EquipmentStatType type, float value)
        {
            return type switch
            {
                EquipmentStatType.HealthFlat => $"HP +{value:0.#}",
                EquipmentStatType.DamageFlat => $"DMG +{value:0.#}",
                EquipmentStatType.AttackCooldownPercent => $"Attack Speed +{value:0.#}%",
                EquipmentStatType.AttackRangeFlat => $"Range +{value:0.##}",
                _ => $"{type} +{value:0.##}"
            };
        }

        private static string ToDisplayName(string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId))
                return string.Empty;

            string normalized = rawId.Replace('_', ' ').Trim();
            if (normalized.Length == 0)
                return rawId;

            StringBuilder builder = new(normalized.Length);
            bool capitalize = true;
            foreach (char character in normalized)
            {
                if (character == ' ')
                {
                    capitalize = true;
                    builder.Append(character);
                    continue;
                }

                builder.Append(capitalize ? char.ToUpperInvariant(character) : character);
                capitalize = false;
            }

            return builder.ToString();
        }
    }
}
