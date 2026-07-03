using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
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
            CombatStats stats = health.GetStats();

            heroNameText.text = hero.HeroName;
            roleText.text = hero.Definition.Role.ToString();
            levelText.text = $"Lv. {hero.Level}";
            damageText.text = $"Damage: {stats.AttackDamage}";
            healthText.text = $"HP: {stats.MaxHealth}";
            upgradeCostText.text = $"Upgrade: {hero.CurrentUpgradeCost} gold";
            skillText.text = $"Skill: {hero.Definition.SkillType}";
        }

        private void RefreshFromHeroDefinition(HeroDefinition definition)
        {
            int level = GetSavedHeroLevel(definition.HeroId);

            int damage = CalculateScaledDamage(definition.BaseDamage, level);
            int health = CalculateScaledHealth(definition.BaseHealth, level);
            int upgradeCost = CalculateUpgradeCost(level);

            heroNameText.text = definition.HeroName;
            roleText.text = definition.Role.ToString();
            levelText.text = $"Lv. {level}";
            damageText.text = $"Damage: {damage}";
            healthText.text = $"HP: {health}";
            upgradeCostText.text = $"Upgrade: {upgradeCost} gold";
            skillText.text = $"Skill: {definition.SkillType}";
        }

        private int GetSavedHeroLevel(string heroId)
        {
            if (SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null)
                return 1;

            HeroProgressData progress =
                SaveManager.Instance.CurrentSave.GetOrCreateHeroProgress(heroId);

            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private int CalculateScaledDamage(int baseDamage, int level)
        {
            return Mathf.RoundToInt(baseDamage * (1f + ((level - 1) * 0.15f)));
        }

        private int CalculateScaledHealth(int baseHealth, int level)
        {
            return Mathf.RoundToInt(baseHealth * (1f + ((level - 1) * 0.20f)));
        }

        private int CalculateUpgradeCost(int level)
        {
            return Mathf.RoundToInt(10 * Mathf.Pow(1.08f, level - 1));
        }

        private void SetEmpty()
        {
            heroNameText.text = "No hero selected";
            roleText.text = "-";
            levelText.text = "-";
            damageText.text = "-";
            healthText.text = "-";
            upgradeCostText.text = "-";
            skillText.text = "-";
        }
    }
}