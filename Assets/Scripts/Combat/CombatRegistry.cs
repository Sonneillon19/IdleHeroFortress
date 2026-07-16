using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Scene-local source of truth for active combat entities.
    /// Units register through HealthComponent, so targeting no longer performs
    /// global tag searches every time a target is required.
    /// </summary>
    [DefaultExecutionOrder(-250)]
    public sealed class CombatRegistry : MonoBehaviour
    {
        public static CombatRegistry Instance { get; private set; }

        [Header("Runtime Debug (read only)")]
        [SerializeField] private List<HealthComponent> heroes = new();
        [SerializeField] private List<HealthComponent> enemies = new();

        [Header("Maintenance")]
        [Min(0.1f)]
        [SerializeField] private float cleanupInterval = 2f;

        private float cleanupTimer;

        public IReadOnlyList<HealthComponent> Heroes => heroes;
        public IReadOnlyList<HealthComponent> Enemies => enemies;
        public int HeroCount => heroes.Count;
        public int EnemyCount => enemies.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[CombatRegistry] Duplicate registry detected. Destroying the new instance.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RegisterExistingEntities();
        }

        private void Update()
        {
            cleanupTimer += Time.unscaledDeltaTime;
            if (cleanupTimer < cleanupInterval)
                return;

            cleanupTimer = 0f;
            RemoveInvalidEntries(heroes);
            RemoveInvalidEntries(enemies);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Register(HealthComponent entity)
        {
            if (entity == null)
                return;

            List<HealthComponent> destination = GetMutableTeamList(entity.Team);
            List<HealthComponent> opposite = GetMutableTeamList(GetOpposingTeam(entity.Team));

            opposite.Remove(entity);

            if (!destination.Contains(entity))
                destination.Add(entity);
        }

        public void Unregister(HealthComponent entity)
        {
            if (entity == null)
                return;

            heroes.Remove(entity);
            enemies.Remove(entity);
        }

        public IReadOnlyList<HealthComponent> GetTeamMembers(CombatTeam team)
        {
            return team == CombatTeam.Enemies ? enemies : heroes;
        }

        public IReadOnlyList<HealthComponent> GetOpponents(CombatTeam team)
        {
            return GetTeamMembers(GetOpposingTeam(team));
        }

        public bool TryGetNearestOpponent(
            HealthComponent seeker,
            float range,
            out HealthComponent nearest)
        {
            nearest = null;

            if (seeker == null || !seeker.IsAlive)
                return false;

            IReadOnlyList<HealthComponent> candidates = GetOpponents(seeker.Team);
            float safeRange = Mathf.Max(0f, range);
            float rangeSqr = safeRange * safeRange;
            float closestSqrDistance = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                HealthComponent candidate = candidates[i];

                if (candidate == null || candidate == seeker || !candidate.IsAlive || !candidate.isActiveAndEnabled)
                    continue;

                float sqrDistance = CombatDistanceUtility.SqrDistance(
                    seeker.transform.position,
                    candidate.transform.position);

                if (sqrDistance > rangeSqr || sqrDistance >= closestSqrDistance)
                    continue;

                closestSqrDistance = sqrDistance;
                nearest = candidate;
            }

            return nearest != null;
        }

        public bool Contains(HealthComponent entity)
        {
            return entity != null && (heroes.Contains(entity) || enemies.Contains(entity));
        }

        private void RegisterExistingEntities()
        {
            HealthComponent[] existing = FindObjectsOfType<HealthComponent>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                HealthComponent entity = existing[i];
                if (entity != null && entity.isActiveAndEnabled)
                    Register(entity);
            }
        }

        private List<HealthComponent> GetMutableTeamList(CombatTeam team)
        {
            return team == CombatTeam.Enemies ? enemies : heroes;
        }

        private static CombatTeam GetOpposingTeam(CombatTeam team)
        {
            return team == CombatTeam.Enemies
                ? CombatTeam.Heroes
                : CombatTeam.Enemies;
        }

        private static void RemoveInvalidEntries(List<HealthComponent> entities)
        {
            for (int i = entities.Count - 1; i >= 0; i--)
            {
                HealthComponent entity = entities[i];
                if (entity == null || !entity.isActiveAndEnabled)
                    entities.RemoveAt(i);
            }
        }
    }
}
