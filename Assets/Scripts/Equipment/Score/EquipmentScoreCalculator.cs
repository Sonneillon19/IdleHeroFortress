using System.Collections.Generic;
using IdleHeroFortress.Equipment.Affixes;
using IdleHeroFortress.Equipment.Rarity;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Score
{
    public static class EquipmentScoreCalculator
    {
        private const float DefaultBaseScore = 10f;
        private const float DefaultScorePerLevel = 1f;
        private const float DefaultScorePerAffix = 5f;
        private const float DefaultPerfectRollScore = 10f;

        public static int Calculate(
            EquipmentDefinition definition,
            EquipmentInstanceData item,
            EquipmentScoreSettings settings,
            EquipmentRarityRuleSet rarityRules)
        {
            return CalculateBreakdown(definition, item, settings, rarityRules).FinalScore;
        }

        public static EquipmentScoreBreakdown CalculateBreakdown(
            EquipmentDefinition definition,
            EquipmentInstanceData item,
            EquipmentScoreSettings settings,
            EquipmentRarityRuleSet rarityRules)
        {
            if (definition == null || item == null)
                return new EquipmentScoreBreakdown(0, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0, 0f);

            float baseScore = settings != null ? settings.BaseScore : DefaultBaseScore;
            float levelScore = Mathf.Max(0, item.Level - 1) * (settings != null ? settings.ScorePerLevel : DefaultScorePerLevel);
            float baseStatsScore = CalculateBaseStatsScore(definition.BaseStats, settings) * item.FusionMultiplier;
            float affixStatsScore = 0f;
            float affixQualityTotal = 0f;
            int affixCount = 0;

            if (item.Affixes != null)
            {
                foreach (EquipmentAffixData affix in item.Affixes)
                {
                    if (affix == null || !affix.IsValid)
                        continue;

                    affixCount++;
                    affixStatsScore += Mathf.Max(0f, affix.Value) * GetStatWeight(affix.StatType, settings);
                    affixQualityTotal += ResolveAffixQuality(definition, affix);
                }
            }

            float averageQuality = affixCount > 0 ? affixQualityTotal / affixCount : 0f;
            float affixCountScore = affixCount * (settings != null ? settings.ScorePerAffix : DefaultScorePerAffix);
            float affixQualityScore = affixQualityTotal * (settings != null ? settings.ScorePerPerfectAffixRoll : DefaultPerfectRollScore);
            float rawScore = baseScore + levelScore + baseStatsScore + affixStatsScore + affixCountScore + affixQualityScore;
            float rarityMultiplier = ResolveRarityMultiplier(item.Rarity, rarityRules);
            int finalScore = Mathf.Max(0, Mathf.RoundToInt(rawScore * rarityMultiplier));

            return new EquipmentScoreBreakdown(
                finalScore,
                rawScore,
                baseScore,
                levelScore,
                baseStatsScore,
                affixStatsScore,
                affixCountScore,
                affixQualityScore,
                rarityMultiplier,
                affixCount,
                averageQuality);
        }

        private static float CalculateBaseStatsScore(
            IReadOnlyList<EquipmentStatValue> stats,
            EquipmentScoreSettings settings)
        {
            if (stats == null)
                return 0f;

            float total = 0f;
            foreach (EquipmentStatValue stat in stats)
            {
                if (stat == null || stat.StatType == EquipmentStatType.None)
                    continue;

                total += Mathf.Max(0f, stat.Value) * GetStatWeight(stat.StatType, settings);
            }

            return total;
        }

        private static float GetStatWeight(EquipmentStatType statType, EquipmentScoreSettings settings)
        {
            if (settings != null)
                return settings.GetStatWeight(statType);

            return statType switch
            {
                EquipmentStatType.HealthFlat => 0.10f,
                EquipmentStatType.DamageFlat => 1f,
                EquipmentStatType.AttackCooldownPercent => 3f,
                EquipmentStatType.AttackRangeFlat => 10f,
                _ => 0f
            };
        }

        private static float ResolveAffixQuality(EquipmentDefinition definition, EquipmentAffixData affix)
        {
            EquipmentAffixDefinition affixDefinition = FindAffixDefinition(definition, affix.AffixId);
            if (affixDefinition == null)
                return 0f;

            float minimum = affixDefinition.MinimumValue;
            float maximum = affixDefinition.MaximumValue;
            if (Mathf.Approximately(minimum, maximum))
                return 1f;

            return Mathf.Clamp01(Mathf.InverseLerp(minimum, maximum, affix.Value));
        }

        private static EquipmentAffixDefinition FindAffixDefinition(EquipmentDefinition definition, string affixId)
        {
            if (definition == null || string.IsNullOrWhiteSpace(affixId) || definition.AffixPool == null)
                return null;

            foreach (EquipmentAffixPoolEntry entry in definition.AffixPool)
            {
                EquipmentAffixDefinition candidate = entry?.Definition;
                if (candidate != null && candidate.AffixId == affixId)
                    return candidate;
            }

            return null;
        }

        private static float ResolveRarityMultiplier(EquipmentRarity rarity, EquipmentRarityRuleSet rarityRules)
        {
            EquipmentRarityRule rule = rarityRules != null ? rarityRules.GetRule(rarity) : null;
            return rule != null ? Mathf.Max(0f, rule.EquipmentScoreMultiplier) : 1f;
        }
    }
}
