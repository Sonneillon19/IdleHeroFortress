using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Automatically attacks a target HealthComponent.
    /// </summary>
    public sealed class AutoAttackComponent : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField] private HealthComponent selfHealth;

        [Header("Target")]
        [SerializeField] private HealthComponent targetHealth;

        private float attackTimer;

        private void Update()
        {
            if (selfHealth == null || targetHealth == null)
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

            PerformAttack(stats);
        }

        private void PerformAttack(CombatStats stats)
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