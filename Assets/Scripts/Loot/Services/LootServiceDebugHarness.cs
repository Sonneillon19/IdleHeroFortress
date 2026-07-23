using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    public sealed class LootServiceDebugHarness : MonoBehaviour
    {
        [SerializeField] private LootTable lootTable;
        [Min(1)]
        [SerializeField] private int simulations = 1;
        [SerializeField] private bool useDeterministicSeed = true;
        [SerializeField] private int seed = 12345;
        [SerializeField] private int waveIndex = 1;
        [SerializeField] private bool isBoss;
        [Min(0f)]
        [SerializeField] private float luckMultiplier = 1f;

        [ContextMenu("Resolve Loot Once")]
        public void ResolveOnce()
        {
            if (LootService.Instance == null)
            {
                Debug.LogWarning("[LootServiceDebugHarness] LootService.Instance is null.", this);
                return;
            }

            LootContext context = BuildContext(0);
            IReadOnlyList<LootResult> results = LootService.Instance.Resolve(lootTable, context);
            LogResults(0, results);
        }

        [ContextMenu("Run Simulations")]
        public void RunSimulations()
        {
            if (LootService.Instance == null)
            {
                Debug.LogWarning("[LootServiceDebugHarness] LootService.Instance is null.", this);
                return;
            }

            int count = Mathf.Max(1, simulations);
            for (int index = 0; index < count; index++)
            {
                IReadOnlyList<LootResult> results = LootService.Instance.Resolve(lootTable, BuildContext(index));
                LogResults(index, results);
            }
        }

        private LootContext BuildContext(int simulationIndex)
        {
            int? resolvedSeed = useDeterministicSeed ? seed + simulationIndex : null;
            return new LootContext(
                "LootDebug",
                "debug_territory",
                waveIndex,
                isBoss,
                luckMultiplier,
                resolvedSeed);
        }

        private void LogResults(int simulationIndex, IReadOnlyList<LootResult> results)
        {
            if (results == null || results.Count == 0)
            {
                Debug.Log($"[LootDebug] Simulation {simulationIndex}: No loot.", this);
                return;
            }

            for (int index = 0; index < results.Count; index++)
                Debug.Log($"[LootDebug] Simulation {simulationIndex}: {results[index]}", this);
        }
    }
}
