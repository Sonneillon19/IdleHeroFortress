using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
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
            if (HeroSelectionManager.Instance == null ||
                HeroSelectionManager.Instance.SelectedHero == null)
            {
                SetEmpty();
                return;
            }

            HeroUnit hero = HeroSelectionManager.Instance.SelectedHero;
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