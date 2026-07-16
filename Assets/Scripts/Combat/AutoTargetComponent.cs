using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Keeps the nearest valid opponent within range using CombatRegistry.
    /// Range is measured on the expedition Y/Z plane; X remains visual depth.
    /// </summary>
    public sealed class AutoTargetComponent : MonoBehaviour
    {
        [SerializeField] private HealthComponent selfHealth;

        // Retained only so existing prefab serialization is not disrupted.
        // Target selection now derives from HealthComponent.Team.
        [SerializeField, HideInInspector] private string targetTag = "Enemy";

        public HealthComponent CurrentTarget { get; private set; }

        private bool missingRegistryWarningLogged;

        private void Awake()
        {
            if (selfHealth == null)
                selfHealth = GetComponent<HealthComponent>();
        }

        private void OnDisable()
        {
            CurrentTarget = null;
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

            if (IsCurrentTargetValid(stats.AttackRange))
                return;

            CurrentTarget = null;
            FindNearestTarget(stats.AttackRange);
        }

        public void ClearTarget()
        {
            CurrentTarget = null;
        }

        private bool IsCurrentTargetValid(float attackRange)
        {
            if (CurrentTarget == null || !CurrentTarget.IsAlive || !CurrentTarget.isActiveAndEnabled)
                return false;

            if (CurrentTarget.Team == selfHealth.Team)
                return false;

            return CombatDistanceUtility.IsWithinRange(
                transform.position,
                CurrentTarget.transform.position,
                attackRange);
        }

        private void FindNearestTarget(float attackRange)
        {
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null)
            {
                if (!missingRegistryWarningLogged)
                {
                    missingRegistryWarningLogged = true;
                    Debug.LogWarning(
                        "[AutoTargetComponent] CombatRegistry is missing. Add one active CombatRegistry to the Combat scene.",
                        this);
                }

                return;
            }

            missingRegistryWarningLogged = false;
            registry.TryGetNearestOpponent(selfHealth, attackRange, out HealthComponent nearest);
            CurrentTarget = nearest;
        }
    }
}
