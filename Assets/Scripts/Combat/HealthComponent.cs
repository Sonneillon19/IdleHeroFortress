using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.UI;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Handles health, incoming damage and death.
    /// </summary>
    public sealed class HealthComponent : MonoBehaviour
    {
        [Header("Combat Stats")]
        [SerializeField] private CombatStats combatStats;
        [SerializeField] private DamagePopupUI damagePopupPrefab;
        [SerializeField]private bool isEnemy;
        public int CurrentHealth { get; private set; }

        public bool IsAlive => CurrentHealth > 0;

        public int CurrentHealthValue => CurrentHealth;

        private void Awake()
        {
            ResetHealth();
        }

        /// <summary>
        /// Resets health to max value.
        /// </summary>
        public void ResetHealth()
        {
            CurrentHealth = combatStats.MaxHealth;
            SetVisualsActive(true);
        }

        /// <summary>
        /// Applies damage.
        /// </summary>
        public void TakeDamage(DamageInfo damageInfo)
        {
            if (!IsAlive)
                return;

            ShowDamagePopup(damageInfo.Amount, damageInfo.IsSkillDamage);
            CurrentHealth -= damageInfo.Amount;

            if (CurrentHealth <= 0)
            {
                CurrentHealth = 0;
                Die();
            }
        }

        /// <summary>
        /// Kills this entity.
        /// </summary>
        private void Die()
        {
            EventBus.Publish(
                new EnemyDiedEvent(
                    gameObject,
                    combatStats.GoldReward
                )
            );

            SetVisualsActive(false);

            Destroy(gameObject, 0.1f);
        }

        /// <summary>
        /// Returns attack values.
        /// </summary>
        public CombatStats GetStats()
        {
            return combatStats;
        }
        private void SetVisualsActive(bool isActive)
        {
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                renderer.enabled = isActive;
            }

            foreach (Canvas canvas in GetComponentsInChildren<Canvas>())
            {
                canvas.enabled = isActive;
            }
        }
        private void ShowDamagePopup(int amount, bool isSkillDamage)
        {
            if (damagePopupPrefab == null)
                return;

            DamagePopupUI popup = Instantiate(
                damagePopupPrefab,
                transform.position + Vector3.up * 1.5f,
                Quaternion.identity
            );

            popup.Initialize(amount, isSkillDamage);
        }

        public void Heal(int amount)
        {
            if (!IsAlive)
                return;

            CombatStats stats = GetStats();

            CurrentHealth += amount;

            if (CurrentHealth > stats.MaxHealth)
            {
                CurrentHealth = stats.MaxHealth;
            }
        }

        public float HealthPercentage
        {
            get
            {
                CombatStats stats = GetStats();

                if (stats.MaxHealth <= 0)
                    return 0f;

                return (float)CurrentHealth / stats.MaxHealth;
            }
        }
    }
}