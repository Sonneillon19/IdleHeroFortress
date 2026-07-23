using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyDefinitionApplier : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private EnemyMovementComponent movementComponent;

        public EnemyDefinition CurrentDefinition { get; private set; }

        private void Awake()
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            if (movementComponent == null)
                movementComponent = GetComponent<EnemyMovementComponent>();
        }

        public void Apply(EnemyDefinition definition)
        {
            if (definition == null || healthComponent == null)
                return;

            CurrentDefinition = definition;
            CombatStats stats = healthComponent.GetStats();

            stats.MaxHealth = definition.MaxHealth;
            stats.AttackDamage = definition.AttackDamage;
            stats.AttackRange = definition.AttackRange;
            stats.AttackCooldown = definition.AttackCooldown;
            stats.GoldReward = definition.GoldReward;

            healthComponent.ResetHealth();

            if (movementComponent != null)
                movementComponent.SetMoveSpeed(definition.MoveSpeed);
        }
    }
}
