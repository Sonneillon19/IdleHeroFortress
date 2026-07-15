using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Finds the nearest valid HealthComponent target within range.
    /// Range is measured on the expedition combat plane (Y/Z), while X is
    /// reserved for visual depth and does not penalize rear rows.
    /// </summary>
    public sealed class AutoTargetComponent : MonoBehaviour
    {
        [SerializeField] private HealthComponent selfHealth;
        [SerializeField] private string targetTag = "Enemy";

        public HealthComponent CurrentTarget { get; private set; }

        private void Awake()
        {
            if (selfHealth == null)
                selfHealth = GetComponent<HealthComponent>();
        }

        private void Update()
        {
            if (selfHealth == null || !selfHealth.IsAlive)
            {
                CurrentTarget = null;
                return;
            }

            CombatStats stats = selfHealth.GetStats();

            if (stats == null)
            {
                CurrentTarget = null;
                return;
            }

            if (CurrentTarget != null)
            {
                bool targetIsValid = CurrentTarget.IsAlive &&
                    CombatDistanceUtility.IsWithinRange(
                        transform.position,
                        CurrentTarget.transform.position,
                        stats.AttackRange
                    );

                if (!targetIsValid)
                    CurrentTarget = null;
                else
                    return;
            }

            FindNearestTarget(stats.AttackRange);
        }

        private void FindNearestTarget(float attackRange)
        {
            CurrentTarget = null;

            GameObject[] possibleTargets = GameObject.FindGameObjectsWithTag(targetTag);
            float closestSqrDistance = float.MaxValue;
            float safeRange = Mathf.Max(0f, attackRange);
            float rangeSqr = safeRange * safeRange;

            foreach (GameObject targetObject in possibleTargets)
            {
                if (targetObject == null || targetObject == gameObject)
                    continue;

                if (!targetObject.TryGetComponent(out HealthComponent targetHealth) ||
                    !targetHealth.IsAlive)
                {
                    continue;
                }

                float sqrDistance = CombatDistanceUtility.SqrDistance(
                    transform.position,
                    targetObject.transform.position
                );

                if (sqrDistance > rangeSqr || sqrDistance >= closestSqrDistance)
                    continue;

                closestSqrDistance = sqrDistance;
                CurrentTarget = targetHealth;
            }
        }
    }
}
