using System;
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
                if (stat == null || stat.StatType == EquipmentStatType.None || Mathf.Approximately(stat.Value, 0f))
                    continue;

                if (builder.Length > 0)
                    builder.Append("  |  ");

                builder.Append(FormatStat(stat.StatType, stat.Value));
            }

            return builder.Length > 0 ? builder.ToString() : "No bonuses";
        }

        public static string FormatStatsMultiline(IReadOnlyList<EquipmentStatValue> stats)
        {
            if (stats == null || stats.Count == 0)
                return "No bonuses";

            StringBuilder builder = new();
            foreach (EquipmentStatValue stat in stats)
            {
                if (stat == null || stat.StatType == EquipmentStatType.None || Mathf.Approximately(stat.Value, 0f))
                    continue;

                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(FormatStat(stat.StatType, stat.Value));
            }

            return builder.Length > 0 ? builder.ToString() : "No bonuses";
        }

        public static string FormatComparison(
            IReadOnlyList<EquipmentStatValue> candidateStats,
            IReadOnlyList<EquipmentStatValue> equippedStats)
        {
            Dictionary<EquipmentStatType, float> candidate = BuildStatMap(candidateStats);
            Dictionary<EquipmentStatType, float> equipped = BuildStatMap(equippedStats);
            HashSet<EquipmentStatType> types = new(candidate.Keys);
            types.UnionWith(equipped.Keys);

            if (types.Count == 0)
                return "No stat difference";

            List<EquipmentStatType> orderedTypes = new(types);
            orderedTypes.Sort((left, right) => ((int)left).CompareTo((int)right));

            StringBuilder builder = new();
            foreach (EquipmentStatType type in orderedTypes)
            {
                if (type == EquipmentStatType.None)
                    continue;

                candidate.TryGetValue(type, out float candidateValue);
                equipped.TryGetValue(type, out float equippedValue);
                float difference = candidateValue - equippedValue;

                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(FormatComparisonLine(type, difference));
            }

            return builder.Length > 0 ? builder.ToString() : "No stat difference";
        }

        public static string FormatItemName(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            string displayName = definition != null && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName
                : item?.DefinitionId ?? "Unknown Equipment";

            int level = item != null ? Math.Max(1, item.Level) : 1;
            return $"{displayName}  Lv.{level}";
        }

        public static string FormatDescription(EquipmentDefinition definition)
        {
            return definition != null && !string.IsNullOrWhiteSpace(definition.Description)
                ? definition.Description
                : "No description available.";
        }

        public static string FormatOwnership(string ownerHeroId, bool selectedHeroOwnsItem)
        {
            if (string.IsNullOrWhiteSpace(ownerHeroId))
                return string.Empty;

            return selectedHeroOwnsItem
                ? "Equipped by this hero"
                : $"Equipped by {ToDisplayName(ownerHeroId)}";
        }

        public static string FormatClassification(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            string slot = definition != null ? definition.Slot.ToString() : "Unknown Slot";
            string rarity = item != null ? item.Rarity.ToString() : "Unknown";
            return $"{slot}  •  {rarity}";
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

        private static Dictionary<EquipmentStatType, float> BuildStatMap(IReadOnlyList<EquipmentStatValue> stats)
        {
            Dictionary<EquipmentStatType, float> result = new();
            if (stats == null)
                return result;

            foreach (EquipmentStatValue stat in stats)
            {
                if (stat == null || stat.StatType == EquipmentStatType.None)
                    continue;

                result.TryGetValue(stat.StatType, out float current);
                result[stat.StatType] = current + stat.Value;
            }

            return result;
        }

        private static string FormatComparisonLine(EquipmentStatType type, float difference)
        {
            string label = GetStatLabel(type);
            string suffix = type == EquipmentStatType.AttackCooldownPercent ? "%" : string.Empty;

            if (Mathf.Approximately(difference, 0f))
                return $"<color=#B8B8B8>{label} ±0{suffix}</color>";

            string color = difference > 0f ? "#55D978" : "#F06A6A";
            string sign = difference > 0f ? "+" : string.Empty;
            return $"<color={color}>{label} {sign}{difference:0.##}{suffix}</color>";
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

        private static string GetStatLabel(EquipmentStatType type)
        {
            return type switch
            {
                EquipmentStatType.HealthFlat => "HP",
                EquipmentStatType.DamageFlat => "DMG",
                EquipmentStatType.AttackCooldownPercent => "Attack Speed",
                EquipmentStatType.AttackRangeFlat => "Range",
                _ => type.ToString()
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
