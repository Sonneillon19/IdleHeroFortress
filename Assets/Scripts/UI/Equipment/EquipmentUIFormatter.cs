using System.Collections.Generic;
using System.Text;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;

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
    }
}
