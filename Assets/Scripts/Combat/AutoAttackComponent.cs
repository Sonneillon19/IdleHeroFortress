using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class AutoAttackComponent : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField] private HealthComponent selfHealth;

        [Header("Targeting")]
        [SerializeField] private AutoTargetComponent autoTarget;

        private float attackTimer;

        internal void ResetCooldown() => attackTimer = 0f;

        private void Update()
        {
            if (selfHealth == null || autoTarget == null)
                return;

            HealthComponent targetHealth = autoTarget.CurrentTarget;

            if (targetHealth == null || !selfHealth.IsAlive || !targetHealth.IsAlive)
                return;

            CombatStats stats = selfHealth.GetStats();
            float deltaTime = TimeManager.Instance != null ? TimeManager.Instance.DeltaTime : Time.deltaTime;
            attackTimer += deltaTime;

            if (attackTimer < stats.AttackCooldown)
                return;

            attackTimer = 0f;
            int damage = EncounterCombatModifiers.ScaleOutgoingDamage(gameObject, stats.AttackDamage);

            selfHealth.PlayAttackMotion(targetHealth.transform);
            targetHealth.TakeDamage(new DamageInfo(
                damage,
                gameObject,
                targetHealth.gameObject
            ));
        }
    }
}
