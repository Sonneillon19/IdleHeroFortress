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

        [Header("Grant Safety")]
        [Tooltip("Must be enabled before Run Grant Simulations can mutate inventory/resources repeatedly.")]
        [SerializeField] private bool allowGrantSimulations;

        [ContextMenu("Resolve Loot Once")]
        public void ResolveOnce()
        {
            if (!TryGetLootService(out LootService service))
                return;

            IReadOnlyList<LootResult> results = service.Resolve(lootTable, BuildContext(0));
            LogResolvedResults(0, results);
        }

        [ContextMenu("Resolve And Grant Once")]
        public void ResolveAndGrantOnce()
        {
            if (!TryGetLootService(out LootService service))
                return;

            LootGrantBatchReport report = service.ResolveAndGrant(lootTable, BuildContext(0));
            LogGrantReport(0, report);
        }

        [ContextMenu("Run Simulations")]
        public void RunSimulations()
        {
            if (!TryGetLootService(out LootService service))
                return;

            int count = Mathf.Max(1, simulations);
            for (int index = 0; index < count; index++)
            {
                IReadOnlyList<LootResult> results = service.Resolve(lootTable, BuildContext(index));
                LogResolvedResults(index, results);
            }
        }

        [ContextMenu("Run Grant Simulations")]
        public void RunGrantSimulations()
        {
            if (!allowGrantSimulations)
            {
                Debug.LogWarning(
                    "[LootServiceDebugHarness] Enable Allow Grant Simulations before running this destructive QA command.",
                    this);
                return;
            }

            if (!TryGetLootService(out LootService service))
                return;

            int count = Mathf.Max(1, simulations);
            for (int index = 0; index < count; index++)
            {
                LootGrantBatchReport report = service.ResolveAndGrant(lootTable, BuildContext(index));
                LogGrantReport(index, report);
            }
        }

        private bool TryGetLootService(out LootService service)
        {
            service = LootService.Instance;
            if (service != null)
                return true;

            Debug.LogWarning("[LootServiceDebugHarness] LootService.Instance is null.", this);
            return false;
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

        private void LogResolvedResults(int simulationIndex, IReadOnlyList<LootResult> results)
        {
            if (results == null || results.Count == 0)
            {
                Debug.Log($"[LootDebug] Simulation {simulationIndex}: No loot.", this);
                return;
            }

            for (int index = 0; index < results.Count; index++)
                Debug.Log($"[LootDebug] Simulation {simulationIndex}: {results[index]}", this);
        }

        private void LogGrantReport(int simulationIndex, LootGrantBatchReport report)
        {
            if (report == null || report.ResultCount == 0)
            {
                Debug.Log($"[LootDebug] Grant simulation {simulationIndex}: Nothing granted.", this);
                return;
            }

            Debug.Log(
                $"[LootDebug] Grant simulation {simulationIndex}: " +
                $"Success={report.SuccessfulResultCount}, Partial={report.PartialResultCount}, " +
                $"Failed={report.FailedResultCount}, TotalAmount={report.TotalGrantedAmount}.",
                this);

            for (int index = 0; index < report.Results.Count; index++)
                Debug.Log($"[LootDebug]   {report.Results[index]}", this);
        }
    }
}
