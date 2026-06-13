using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyDefinitionApplier : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private EnemyAttackComponent attackComponent;
        [SerializeField] private EnemyMovementComponent movementComponent;

        private void Awake()
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            if (attackComponent == null)
                attackComponent = GetComponent<EnemyAttackComponent>();

            if (movementComponent == null)
                movementComponent = GetComponent<EnemyMovementComponent>();
        }

        public void Apply(EnemyDefinition definition)
        {
            if (definition == null)
                return;

            CombatStats stats = healthComponent.GetStats();

            stats.MaxHealth = definition.MaxHealth;
            stats.AttackDamage = definition.AttackDamage;
            stats.AttackRange = definition.AttackRange;
            stats.AttackCooldown = definition.AttackCooldown;
            stats.GoldReward = definition.GoldReward;

            healthComponent.ResetHealth();

            if (attackComponent != null)
            {
                attackComponent.SetAttackStats(
                    definition.AttackDamage,
                    definition.AttackCooldown
                );
            }

            if (movementComponent != null)
            {
                movementComponent.SetMoveSpeed(definition.MoveSpeed);
            }
        }
    }
}