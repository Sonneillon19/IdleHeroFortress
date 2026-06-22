using IdleHeroFortress.Combat;
using UnityEngine;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroUnit : MonoBehaviour
    {
        [Header("Definition")]
        [SerializeField] private HeroDefinition heroDefinition;

        [Header("Progression")]
        [SerializeField] private int level = 1;
        [SerializeField] private int baseUpgradeCost = 25;

        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;

        public HeroDefinition Definition => heroDefinition;
        public string HeroId => heroDefinition != null ? heroDefinition.HeroId : "undefined";
        public string HeroName => heroDefinition != null ? heroDefinition.HeroName : "Unknown Hero";
        public int Level => level;
        public int CurrentUpgradeCost => baseUpgradeCost * level;

        private void Awake()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            ApplyLevelStats();
        }

        public void Initialize(HeroDefinition definition)
        {
            heroDefinition = definition;
            LoadProgress();
            ApplyLevelStats();
        }

        public void LevelUp()
        {
            level++;
            SaveProgress();
            ApplyLevelStats();

            Debug.Log($"[HeroUnit] {HeroName} upgraded to level {level}");
        }

        private void ApplyLevelStats()
        {
            if (healthComponent == null || heroDefinition == null)
                return;

            CombatStats stats = healthComponent.GetStats();

            stats.AttackDamage = heroDefinition.BaseDamage + ((level - 1) * 5);
            stats.MaxHealth = heroDefinition.BaseHealth + ((level - 1) * 20);
            stats.AttackCooldown = heroDefinition.AttackCooldown;
            stats.AttackRange = heroDefinition.AttackRange;

            healthComponent.ResetHealth();
        }

        private void LoadProgress()
        {
            if (heroDefinition == null)
                return;

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
            {
                level = 1;
                return;
            }

            HeroProgressData progress =
                SaveManager.Instance.CurrentSave.GetOrCreateHeroProgress(heroDefinition.HeroId);

            level = Mathf.Max(1, progress.Level);
        }

        private void SaveProgress()
        {
            if (heroDefinition == null)
                return;

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            HeroProgressData progress =
                SaveManager.Instance.CurrentSave.GetOrCreateHeroProgress(heroDefinition.HeroId);

            progress.Level = level;
        }
    }
}