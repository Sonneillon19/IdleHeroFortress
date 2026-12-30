using System;
using System.Collections.Generic;
using System.Text;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.UI.Equipment
{
    internal static class EquipmentUIFormatter
    {
        public static string FormatStats(IReadOnlyList<EquipmentStatValue> stats) => FormatMap(BuildStatMap(stats, null), false);
        public static string FormatStatsMultiline(IReadOnlyList<EquipmentStatValue> stats) => FormatMap(BuildStatMap(stats, null), true);

        public static string FormatStats(EquipmentDefinition definition, EquipmentInstanceData item) =>
            FormatMap(BuildStatMap(definition?.BaseStats, item?.Affixes, EquipmentStatResolver.BaseStatMultiplier(item)), false);

        public static string FormatStatsMultiline(EquipmentDefinition definition, EquipmentInstanceData item) =>
            FormatMap(BuildStatMap(definition?.BaseStats, item?.Affixes, EquipmentStatResolver.BaseStatMultiplier(item)), true);

        public static string FormatComparison(
            EquipmentDefinition candidateDefinition,
            EquipmentInstanceData candidateItem,
            EquipmentDefinition equippedDefinition,
            EquipmentInstanceData equippedItem)
        {
            Dictionary<EquipmentStatType, float> candidate = BuildStatMap(candidateDefinition?.BaseStats, candidateItem?.Affixes, EquipmentStatResolver.BaseStatMultiplier(candidateItem));
            Dictionary<EquipmentStatType, float> equipped = BuildStatMap(equippedDefinition?.BaseStats, equippedItem?.Affixes, EquipmentStatResolver.BaseStatMultiplier(equippedItem));
            HashSet<EquipmentStatType> types = new(candidate.Keys);
            types.UnionWith(equipped.Keys);
            List<EquipmentStatType> ordered = new(types);
            ordered.Sort((left, right) => ((int)left).CompareTo((int)right));
            StringBuilder builder = new();
            int candidateScore = GetEquipmentScore(candidateDefinition, candidateItem);
            int equippedScore = GetEquipmentScore(equippedDefinition, equippedItem);
            int scoreDifference = candidateScore - equippedScore;
            builder.Append(FormatScoreComparisonLine(scoreDifference));

            foreach (EquipmentStatType type in ordered)
            {
                candidate.TryGetValue(type, out float candidateValue);
                equipped.TryGetValue(type, out float equippedValue);
                builder.AppendLine();
                builder.Append(FormatComparisonLine(type, candidateValue - equippedValue));
            }
            return builder.ToString();
        }

        public static string FormatItemName(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            string displayName = definition != null && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName : item?.DefinitionId ?? "Unknown Equipment";
            return $"{displayName}  Lv.{Math.Max(1, item?.Level ?? 1)}";
        }

        public static string FormatDescription(EquipmentDefinition definition) =>
            definition != null && !string.IsNullOrWhiteSpace(definition.Description)
                ? definition.Description : "No description available.";

        public static string FormatOwnership(string ownerHeroId, bool selectedHeroOwnsItem)
        {
            if (string.IsNullOrWhiteSpace(ownerHeroId)) return string.Empty;
            return selectedHeroOwnsItem ? "Equipado" : $"En uso por {ToDisplayName(ownerHeroId)}";
        }

        internal static string SlotLabel(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => "Arma",
            EquipmentSlot.Helmet => "Casco",
            EquipmentSlot.Armor => "Armadura",
            EquipmentSlot.Gloves => "Guantes",
            EquipmentSlot.Boots => "Botas",
            EquipmentSlot.Accessory => "Accesorio",
            _ => "Equipo"
        };

        public static string FormatClassification(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            string slot = definition != null ? SlotLabel(definition.Slot) : "Equipo";
            string rarity = item != null ? FormatRarity(item.Rarity) : "Unknown";
            int affixCount = item?.Affixes?.Count ?? 0;
            int score = GetEquipmentScore(definition, item);
            string scoreText = score > 0 ? $"  •  Poder {ResourceAmountFormatter.FormatAmount(score)}" : string.Empty;
            return affixCount > 0
                ? $"{slot}  •  {rarity}  •  {affixCount} " + (affixCount == 1 ? "afijo" : "afijos") + scoreText
                : $"{slot}  •  {rarity}" + scoreText;
        }

        public static string FormatRarity(EquipmentRarity rarity)
        {
            string label = rarity switch
            {
                EquipmentRarity.Common => "Común",
                EquipmentRarity.Uncommon => "Poco común",
                EquipmentRarity.Rare => "Rara",
                EquipmentRarity.Epic => "Épica",
                EquipmentRarity.Legendary => "Legendaria",
                EquipmentRarity.Mythic => "Mítica",
                _ => rarity.ToString()
            };
            return RarityPalette.Tint(label, RarityPalette.Text(rarity));
        }

        private static Dictionary<EquipmentStatType, float> BuildStatMap(
            IReadOnlyList<EquipmentStatValue> baseStats,
            IReadOnlyList<EquipmentAffixData> affixes, float baseMultiplier = 1f)
        {
            Dictionary<EquipmentStatType, float> result = new();
            if (baseStats != null)
            {
                foreach (EquipmentStatValue stat in baseStats)
                    if (stat != null) Add(result, stat.StatType, stat.Value * baseMultiplier);
            }
            if (affixes != null)
            {
                foreach (EquipmentAffixData affix in affixes)
                    if (affix != null && affix.IsValid) Add(result, affix.StatType, affix.Value);
            }
            return result;
        }

        private static void Add(Dictionary<EquipmentStatType, float> map, EquipmentStatType type, float value)
        {
            if (type == EquipmentStatType.None || Mathf.Approximately(value, 0f)) return;
            map.TryGetValue(type, out float current);
            map[type] = current + value;
        }

        private static string FormatMap(Dictionary<EquipmentStatType, float> map, bool multiline)
        {
            if (map.Count == 0) return "No bonuses";
            List<EquipmentStatType> ordered = new(map.Keys);
            ordered.Sort((a, b) => ((int)a).CompareTo((int)b));
            StringBuilder builder = new();
            foreach (EquipmentStatType type in ordered)
            {
                if (builder.Length > 0) builder.Append(multiline ? "\n" : "  |  ");
                builder.Append(FormatStat(type, map[type]));
            }
            return builder.ToString();
        }


        private static int GetEquipmentScore(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            InventoryService inventory = InventoryService.Instance;
            return inventory != null ? inventory.GetEquipmentScore(item, definition) : 0;
        }

        private static string FormatScoreComparisonLine(int difference)
        {
            if (difference == 0)
                return "<color=#B8B8B8>Power ±0</color>";

            string color = difference > 0 ? "#55D978" : "#F06A6A";
            string sign = difference > 0 ? "+" : string.Empty;
            return $"<color={color}>Power {sign}{ResourceAmountFormatter.FormatAmount(difference)}</color>";
        }

        private static string FormatComparisonLine(EquipmentStatType type, float difference)
        {
            string suffix = type == EquipmentStatType.AttackCooldownPercent ? "%" : string.Empty;
            if (Mathf.Approximately(difference, 0f)) return $"<color=#B8B8B8>{GetStatLabel(type)} ±0{suffix}</color>";
            string color = difference > 0f ? "#55D978" : "#F06A6A";
            string sign = difference > 0f ? "+" : string.Empty;
            return $"<color={color}>{GetStatLabel(type)} {sign}{difference:0.##}{suffix}</color>";
        }

        internal static string FormatStat(EquipmentStatType type, float value) => type switch
        {
            EquipmentStatType.HealthFlat => $"Vida +{value:0.#}",
            EquipmentStatType.DamageFlat => $"Daño +{value:0.#}",
            EquipmentStatType.AttackCooldownPercent => $"Vel. +{value:0.#}%",
            EquipmentStatType.AttackRangeFlat => $"Alcance +{value:0.##}",
            _ => $"{type} +{value:0.##}"
        };

        private static string GetStatLabel(EquipmentStatType type) => type switch
        {
            EquipmentStatType.HealthFlat => "Vida",
            EquipmentStatType.DamageFlat => "Daño",
            EquipmentStatType.AttackCooldownPercent => "Vel. de ataque",
            EquipmentStatType.AttackRangeFlat => "Alcance",
            _ => type.ToString()
        };

        private static string ToDisplayName(string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId)) return string.Empty;
            string normalized = rawId.Replace('_', ' ').Trim();
            StringBuilder builder = new(normalized.Length);
            bool capitalize = true;
            foreach (char c in normalized)
            {
                if (c == ' ') { capitalize = true; builder.Append(c); continue; }
                builder.Append(capitalize ? char.ToUpperInvariant(c) : c);
                capitalize = false;
            }
            return builder.ToString();
        }
    }
}
