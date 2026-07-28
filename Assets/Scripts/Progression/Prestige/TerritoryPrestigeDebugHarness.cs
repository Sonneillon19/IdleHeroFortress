using IdleHeroFortress.Combat;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression.Prestige
{
    public sealed class TerritoryPrestigeDebugHarness : MonoBehaviour
    {
        [Min(1)] [SerializeField] private int debugCycleWave = 25;

        [ContextMenu("Prestige Debug/Set Active Cycle Wave")]
        private void SetActiveCycleWave()
        {
            TerritoryManager manager = TerritoryManager.Instance;
            TerritoryProgressData progress = manager?.ActiveProgress;
            if (progress == null)
            {
                Debug.LogWarning("[TerritoryPrestigeDebugHarness] Active territory progress is unavailable.", this);
                return;
            }

            WaveManager waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager == null)
            {
                Debug.LogWarning("[TerritoryPrestigeDebugHarness] WaveManager is unavailable.", this);
                return;
            }

            int safeWave = Mathf.Max(1, debugCycleWave);

            // The previous implementation changed only the saved TerritoryProgressData.
            // The live WaveManager and its active encounter continued running the old wave,
            // so the next victory restored that runtime value.
            EncounterDirector.Instance?.CancelCurrentEncounter("Prestige debug wave changed.");
            waveManager.SetActiveWaveForDebug(safeWave);
            manager.PersistActiveProgress(true);

            Debug.Log(
                $"[TerritoryPrestigeDebugHarness] Active expedition and cycle best moved exactly to wave {safeWave}. " +
                $"Historical best remains {progress.HighestWaveReached}.",
                this);
        }

        [ContextMenu("Prestige Debug/Log Active Preview")]
        private void LogActivePreview()
        {
            if (TerritoryPrestigeSystem.Instance == null)
            {
                Debug.LogWarning("[TerritoryPrestigeDebugHarness] TerritoryPrestigeSystem is missing.", this);
                return;
            }

            TerritoryPrestigePreview preview = TerritoryPrestigeSystem.Instance.GetActivePreview();
            Debug.Log(
                $"[TerritoryPrestigeDebugHarness] Territory={preview.TerritoryId}, " +
                $"Current={preview.CurrentWave}, CycleBest={preview.CycleBestWave}, " +
                $"HistoricalBest={preview.HistoricalBestWave}, Reward={preview.Reward}, " +
                $"Balance={preview.CurrentCurrency}, CanPrestige={preview.CanPrestige}.", this);
        }

        [ContextMenu("Prestige Debug/Execute Active Prestige")]
        private void ExecuteActivePrestige()
        {
            TerritoryPrestigeResult result = TerritoryPrestigeSystem.Instance != null
                ? TerritoryPrestigeSystem.Instance.PrestigeActiveTerritory()
                : TerritoryPrestigeResult.Failed(TerritoryPrestigeFailureReason.ServiceUnavailable, string.Empty, "TerritoryPrestigeSystem is missing.");
            Debug.Log($"[TerritoryPrestigeDebugHarness] Success={result.Success}. {result.Message}", this);
        }
    }
}
