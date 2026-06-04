using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Finds the nearest valid HealthComponent target within range.
    /// </summary>
    public sealed class AutoTargetComponent : MonoBehaviour
    {
        [SerializeField] private HealthComponent selfHealth;
        [SerializeField] private string targetTag = "Enemy";

        public HealthComponent CurrentTarget { get; private set; }

        private void Update()
        {
            if (selfHealth == null || !selfHealth.IsAlive)
            {
                CurrentTarget = null;
                return;
            }

            if (CurrentTarget != null && CurrentTarget.IsAlive)
                return;

            FindNearestTarget();
        }

        private void FindNearestTarget()
        {
            CurrentTarget = null;

            GameObject[] possibleTargets = GameObject.FindGameObjectsWithTag(targetTag);

            float closestDistance = float.MaxValue;
            CombatStats stats = selfHealth.GetStats();

            foreach (GameObject targetObject in possibleTargets)
            {
                if (targetObject == gameObject)
                    continue;

                HealthComponent targetHealth = targetObject.GetComponent<HealthComponent>();

                if (targetHealth == null || !targetHealth.IsAlive)
                    continue;

                float distance = Vector3.Distance(transform.position, targetObject.transform.position);

                if (distance > stats.AttackRange)
                    continue;

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    CurrentTarget = targetHealth;
                }
            }
        }
    }
}