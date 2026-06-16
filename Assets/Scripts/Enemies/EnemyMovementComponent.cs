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
        [SerializeField] private AutoTargetComponent autoTarget;
        [SerializeField] private Transform baseTarget;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float stopDistance = 0.25f;

        public bool HasReachedBase { get; private set; }

        private void Awake()
        {
            if (selfHealth == null)
                selfHealth = GetComponent<HealthComponent>();

            if (autoTarget == null)
                autoTarget = GetComponent<AutoTargetComponent>();
        }

        private void Update()
        {
            if (selfHealth == null || !selfHealth.IsAlive)
                return;

            if (HasReachedBase)
                return;

            if (autoTarget != null && autoTarget.CurrentTarget != null)
                return;

            MoveToBaseTarget();
        }

        public void SetBaseTarget(Transform target)
        {
            baseTarget = target;
        }

        public void SetMoveSpeed(float speed)
        {
            moveSpeed = speed;
        }

        private void MoveToBaseTarget()
        {
            if (baseTarget == null)
                return;

            float deltaTime = TimeManager.Instance != null
                ? TimeManager.Instance.DeltaTime
                : Time.deltaTime;

            Vector3 targetPosition = baseTarget.position;
            targetPosition.y = transform.position.y;

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed * deltaTime
            );

            float distanceToBase = Vector3.Distance(
                transform.position,
                targetPosition
            );

            if (distanceToBase <= stopDistance)
            {
                ReachBase();
            }
        }

        private void ReachBase()
        {
            HasReachedBase = true;

            Debug.Log("[EnemyMovementComponent] Enemy reached base.");

            EventBus.Publish(
                new EnemyReachedBaseEvent(gameObject)
            );

            Destroy(gameObject);
        }
    }
}