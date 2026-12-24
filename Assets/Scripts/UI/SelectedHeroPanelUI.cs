using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Managers;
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
            heroNameText.color = RarityPalette.Text(hero.Definition.Rarity);
            roleText.text = hero.Definition.Role.ToString();
            levelText.text = $"Lv. {hero.Level}";
            damageText.text = $"Daño: {DisplayedDamage(stats?.AttackDamage ?? 0)}";
            healthText.text = $"HP: {(stats != null ? stats.MaxHealth : 0)}";
            upgradeCostText.text = $"Upgrade: {hero.CurrentUpgradeCost} gold";
            skillText.text = $"Skill: {hero.Definition.SkillType}";
        }

        private void RefreshFromHeroDefinition(HeroDefinition definition)
        {
            int level = GetSavedHeroLevel(definition.HeroId);
            HeroRuntimeStats runtimeStats = HeroRuntimeStatsCalculator.Calculate(definition, level, definition.HeroId);

            heroNameText.text = definition.HeroName;
            heroNameText.color = RarityPalette.Text(definition.Rarity);
            roleText.text = definition.Role.ToString();
            levelText.text = $"Lv. {level}";
            damageText.text = $"Daño: {DisplayedDamage(runtimeStats.AttackDamage)}";
            healthText.text = $"HP: {runtimeStats.MaxHealth}";
            upgradeCostText.text = $"Upgrade: {runtimeStats.UpgradeCost} gold";
            skillText.text = $"Skill: {definition.SkillType}";
        }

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
