using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyAttackComponent : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent selfHealth;

        [Header("Attack Settings")]
        [SerializeField] private float attackCooldown = 1.5f;
        [SerializeField] private int attackDamage = 5;
        public bool HasTargetInRange { get; private set; }

        private float attackTimer;

        private void Awake()
        {
            if (selfHealth == null)
            {
                selfHealth = GetComponent<HealthComponent>();
            }
        }

        private void Update()
        {
            if (selfHealth == null || !selfHealth.IsAlive)
                return;

            HeroUnit targetHero = FindTargetHero();
            HasTargetInRange = targetHero != null;

            if (targetHero == null)
                return;

            HealthComponent targetHealth = targetHero.GetComponent<HealthComponent>();

            if (targetHealth == null || !targetHealth.IsAlive)
                return;

            float deltaTime = TimeManager.Instance != null
                ? TimeManager.Instance.DeltaTime
                : Time.deltaTime;

            attackTimer += deltaTime;

            if (attackTimer < attackCooldown)
                return;

            attackTimer = 0f;

            DamageInfo damageInfo = new DamageInfo(
                attackDamage,
                gameObject,
                targetHero.gameObject
            );

            targetHealth.TakeDamage(damageInfo);
        }

       private HeroUnit FindTargetHero()
        {
            var heroes = HeroFinder.GetAllHeroes();

            HeroUnit closestHero = null;
            float closestDistance = float.MaxValue;

            CombatStats stats = selfHealth.GetStats();
            float attackRange = stats.AttackRange;

            foreach (HeroUnit hero in heroes)
            {
                if (hero == null)
                    continue;

                HealthComponent health = hero.GetComponent<HealthComponent>();

                if (health == null || !health.IsAlive)
                    continue;

                float distance = Vector3.Distance(
                    transform.position,
                    hero.transform.position
                );

                if (distance > attackRange)
                    continue;

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestHero = hero;
                }
            }

            return closestHero;
        }
        public void SetAttackStats(int damage, float cooldown)
        {
            attackDamage = damage;
            attackCooldown = cooldown;
        }
    }
}