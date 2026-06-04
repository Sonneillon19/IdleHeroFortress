using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroUnit : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string heroId = "hero_test";

        [Header("Progression")]
        [SerializeField] private int level = 1;
        [SerializeField] private int baseUpgradeCost = 25;

        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;

        public string HeroId => heroId;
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

        public void LevelUp()
        {
            level++;
            ApplyLevelStats();

            Debug.Log($"[HeroUnit] {heroId} upgraded to level {level}");
        }

        private void ApplyLevelStats()
        {
            if (healthComponent == null)
                return;

            CombatStats stats = healthComponent.GetStats();

            stats.AttackDamage = 10 + ((level - 1) * 5);
            stats.MaxHealth = 100 + ((level - 1) * 20);

            healthComponent.ResetHealth();
        }
    }
}