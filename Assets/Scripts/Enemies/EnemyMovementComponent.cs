using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyMovementComponent : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent selfHealth;
        [SerializeField] private EnemyAttackComponent enemyAttackComponent;
        [SerializeField] private Transform baseTarget;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float stopDistance = 0.25f;

        public bool HasReachedBase { get; private set; }

        private void Awake()
        {
            if (selfHealth == null)
                selfHealth = GetComponent<HealthComponent>();

            if (enemyAttackComponent == null)
                enemyAttackComponent = GetComponent<EnemyAttackComponent>();
        }

        private void Update()
        {
            if (selfHealth == null || !selfHealth.IsAlive)
                return;

            if (HasReachedBase)
                return;

            if (enemyAttackComponent != null && enemyAttackComponent.HasTargetInRange)
                return;

            MoveToBaseTarget();
        }

        private void MoveToBaseTarget()
        {
            if (baseTarget == null)
                return;

            float deltaTime = TimeManager.Instance != null
                ? TimeManager.Instance.DeltaTime
                : Time.deltaTime;

            transform.position = Vector3.MoveTowards(
                transform.position,
                baseTarget.position,
                moveSpeed * deltaTime
            );

            float distanceToBase = Vector3.Distance(
                transform.position,
                baseTarget.position
            );

            if (distanceToBase <= stopDistance)
            {
                ReachBase();
            }
        }
        private void ReachBase()
        {
            HasReachedBase = true;

            Debug.Log("[EnemyMovementComponent] Enemy reached the base.");

            EventBus.Publish(
                new EnemyReachedBaseEvent(gameObject)
            );

            Destroy(gameObject);
        }
        public void SetBaseTarget(Transform target)
        {
            baseTarget = target;
        }
        public void SetMoveSpeed(float speed)
        {
            moveSpeed = speed;
        }
    }
}