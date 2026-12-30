using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class SelectedHeroPanelUI : MonoBehaviour
    {
        [Header("Labels")]
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text damageText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text upgradeCostText;
        [SerializeField] private TMP_Text skillText;

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (HeroSelectionManager.Instance == null)
            {
                SetEmpty();
                return;
            }

            HeroUnit selectedHero = HeroSelectionManager.Instance.SelectedHero;

            if (selectedHero != null)
            {
                RefreshFromHeroUnit(selectedHero);
                return;
            }

            HeroDefinition selectedDefinition =
                HeroSelectionManager.Instance.SelectedHeroDefinition;

            if (selectedDefinition != null)
            {
                RefreshFromHeroDefinition(selectedDefinition);
                return;
            }

            SetEmpty();
        }

        private void RefreshFromHeroUnit(HeroUnit hero)
        {
            HealthComponent health = hero.GetComponent<HealthComponent>();
            CombatStats stats = health != null ? health.GetStats() : null;

            heroNameText.text = hero.HeroName;
            heroNameText.color = RarityPalette.Text(hero.Definition.CurrentRarity);
            roleText.text = RoleName(hero.Definition.Role);
            levelText.text = $"Nv. {hero.Level}";
            damageText.text = $"Daño: {ResourceAmountFormatter.FormatAmount(DisplayedDamage(stats?.AttackDamage ?? 0))}";
            healthText.text = $"Vida: {ResourceAmountFormatter.FormatAmount(stats?.MaxHealth ?? 0)}";
            ShowUpgradeCost(hero.Definition, hero.Level);
            skillText.text = SkillName(hero.Definition);
        }

        private void RefreshFromHeroDefinition(HeroDefinition definition)
        {
            int level = GetSavedHeroLevel(definition.HeroId);
            HeroRuntimeStats runtimeStats = HeroRuntimeStatsCalculator.Calculate(definition, level, definition.HeroId);

            heroNameText.text = definition.HeroName;
            heroNameText.color = RarityPalette.Text(definition.CurrentRarity);
            roleText.text = RoleName(definition.Role);
            levelText.text = $"Nv. {level}";
            damageText.text = $"Daño: {ResourceAmountFormatter.FormatAmount(DisplayedDamage(runtimeStats.AttackDamage))}";
            healthText.text = $"Vida: {ResourceAmountFormatter.FormatAmount(runtimeStats.MaxHealth)}";
            ShowUpgradeCost(definition, level);
            skillText.text = SkillName(definition);
        }

        private int lastCostLevel;
        private int lastCostQuantity;
        private HeroDefinition lastCostHero;
        private HeroRarity lastCostRarity;
        private void ShowUpgradeCost(HeroDefinition definition, int level)
        {
            if (lastCostHero == definition && lastCostRarity == definition.CurrentRarity &&
                lastCostLevel == level && lastCostQuantity == UpgradeBatch.Quantity) return;
            lastCostRarity = definition.CurrentRarity;
            lastCostHero = definition;
            lastCostLevel = level;
            lastCostQuantity = UpgradeBatch.Quantity;
            int count = HeroRuntimeStatsCalculator.GetBatchCount(definition, level, lastCostQuantity);
            upgradeCostText.text = count == 0 ? "Nivel máximo" : $"{ResourceAmountFormatter.FormatAmount(HeroRuntimeStatsCalculator.GetBatchCost(definition, level, count))} oro";
        }

        private static string RoleName(HeroRole role) => role switch
        {
            HeroRole.Tank => "Tanque",
            HeroRole.Support => "Apoyo",
            _ => "DPS"
        };

        private static string SkillName(HeroDefinition hero) => !string.IsNullOrWhiteSpace(hero.SkillName)
            ? hero.SkillName
            : hero.SkillType switch
        {
            HeroSkillType.MagicShot => "Daño mágico",
            HeroSkillType.PowerStrike => "Golpe potente",
            HeroSkillType.QuickShot => "Disparo rápido",
            HeroSkillType.Heal => "Curación",
            _ => "Sin habilidad"
        };

        private static int DisplayedDamage(int damage)
        {
            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            float modifier = territory?.GetModifier(TerritoryModifierType.HeroDamageMultiplier, 1f) ?? 1f;
            return Mathf.RoundToInt(damage * TerritoryRuntimeModifierResolver.Resolve(
                territory, MetaModifierType.HeroDamageMultiplier, modifier));
        }

        private int GetSavedHeroLevel(string heroId)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return 1;

            HeroProgressData progress = SaveManager.Instance.CurrentSave
                .GetOrCreateHeroProgress(heroId);

            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void SetEmpty()
        {
            lastCostLevel = 0;
            heroNameText.text = "No hero selected";
            heroNameText.color = Color.white;
            roleText.text = "-";
            levelText.text = "-";
            damageText.text = "-";
            healthText.text = "-";
            upgradeCostText.text = "-";
            skillText.text = "-";
        }
    }
}
