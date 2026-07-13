using System;
using System.Collections.Generic;
using IdleHeroFortress.Enemies;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    [Serializable]
    public sealed class EncounterRuntime
    {
        [SerializeField] private string runtimeId;
        [SerializeField] private EncounterContext context;
        [SerializeField] private EncounterState state;
        [SerializeField] private List<EnemyDefinition> plannedEnemies = new();
        [SerializeField] private float startedAtRealtime;
        [SerializeField] private float resolvedAtRealtime;

        public string RuntimeId => runtimeId;
        public EncounterContext Context => context;
        public EncounterState State => state;
        public IReadOnlyList<EnemyDefinition> PlannedEnemies => plannedEnemies;
        public float StartedAtRealtime => startedAtRealtime;
        public float ResolvedAtRealtime => resolvedAtRealtime;
        public float ElapsedRealtime => startedAtRealtime <= 0f
            ? 0f
            : Mathf.Max(0f, (resolvedAtRealtime > 0f ? resolvedAtRealtime : Time.realtimeSinceStartup) - startedAtRealtime);

        public EncounterRuntime(EncounterContext encounterContext)
        {
            context = encounterContext ?? throw new ArgumentNullException(nameof(encounterContext));
            runtimeId = BuildRuntimeId(encounterContext);
            state = EncounterState.Preparing;
        }

        public void SetPlannedEnemies(IEnumerable<EnemyDefinition> definitions)
        {
            plannedEnemies.Clear();

            if (definitions == null)
                return;

            foreach (EnemyDefinition definition in definitions)
            {
                if (definition != null)
                    plannedEnemies.Add(definition);
            }
        }

        public bool TrySetState(EncounterState nextState)
        {
            if (!IsValidTransition(state, nextState))
                return false;

            state = nextState;

            if (nextState == EncounterState.Running && startedAtRealtime <= 0f)
                startedAtRealtime = Time.realtimeSinceStartup;

            if (nextState == EncounterState.Completed ||
                nextState == EncounterState.Failed ||
                nextState == EncounterState.Cancelled)
            {
                resolvedAtRealtime = Time.realtimeSinceStartup;
            }

            return true;
        }

        private static string BuildRuntimeId(EncounterContext encounterContext)
        {
            return $"{encounterContext.TerritoryId}:wave_{encounterContext.WaveNumber}:" +
                   $"{encounterContext.EncounterType}:retry_{encounterContext.RetryCount}";
        }

        private static bool IsValidTransition(EncounterState current, EncounterState next)
        {
            if (current == next)
                return true;

            return current switch
            {
                EncounterState.Preparing => next == EncounterState.Ready || next == EncounterState.Cancelled,
                EncounterState.Ready => next == EncounterState.Running || next == EncounterState.Cancelled,
                EncounterState.Running => next == EncounterState.Resolving || next == EncounterState.Cancelled,
                EncounterState.Resolving => next == EncounterState.Completed || next == EncounterState.Failed || next == EncounterState.Cancelled,
                _ => false
            };
        }
    }
}
