using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Automatically attacks the current target provided by AutoTargetComponent.
    /// </summary>
    public sealed class AutoAttackComponent : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField] private HealthComponent selfHealth;

        [Header("Targeting")]
        [SerializeField] private AutoTargetComponent autoTarget;

        private float attackTimer;

        private void Update()
        {
            if (selfHealth == null || autoTarget == null)
                return;

            HealthComponent targetHealth = autoTarget.CurrentTarget;

            if (targetHealth == null)
                return;

            if (!selfHealth.IsAlive || !targetHealth.IsAlive)
                return;

            CombatStats stats = selfHealth.GetStats();

            float deltaTime = TimeManager.Instance != null
                ? TimeManager.Instance.DeltaTime
                : Time.deltaTime;

            attackTimer += deltaTime;

            if (attackTimer < stats.AttackCooldown)
                return;

            attackTimer = 0f;
            PerformAttack(stats, targetHealth);
        }

        private void PerformAttack(CombatStats stats, HealthComponent targetHealth)
        {
            DamageInfo damageInfo = new DamageInfo(
                stats.AttackDamage,
                gameObject,
                targetHealth.gameObject
            );

            targetHealth.TakeDamage(damageInfo);
        }
    }
}