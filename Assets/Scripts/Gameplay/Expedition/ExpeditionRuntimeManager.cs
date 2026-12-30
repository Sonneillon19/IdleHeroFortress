using System.Collections;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Expedition
{
    /// <summary>
    /// Single runtime entry point for territory travel and save-runtime rebuilds.
    /// It coordinates existing systems; it does not own combat or progression rules.
    /// </summary>
    public sealed class ExpeditionRuntimeManager : MonoBehaviour
    {
        public static ExpeditionRuntimeManager Instance { get; private set; }

        [Header("Timing")]
        [SerializeField, Min(0)] private int cleanupFramesBeforeRestart = 1;

        [Header("Debug")]
        [SerializeField] private bool logTransitions = true;

        public bool IsTransitioning { get; private set; }
        public string LastFailureReason { get; private set; } = string.Empty;

        private Coroutine transitionCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public bool TravelToTerritory(string territoryId)
        {
            if (string.IsNullOrWhiteSpace(territoryId))
                return Fail("Territory id is empty.");

            TerritoryManager territoryManager = TerritoryManager.Instance;
            if (territoryManager == null || !territoryManager.IsReady)
                return Fail("TerritoryManager is not ready.");

            if (!territoryManager.IsUnlocked(territoryId))
                return Fail("The selected territory is locked.");

            if (territoryManager.ActiveTerritory?.TerritoryId == territoryId)
                return Fail("Ya estás en este territorio.");

            return BeginTransition(TravelRoutine(territoryId));
        }

        public bool RebuildAfterSaveReload()
        {
            return BeginTransition(RebuildFromCurrentSaveRoutine("Save reloaded."));
        }

        public bool RebuildAfterFreshSave()
        {
            return BeginTransition(RebuildFromCurrentSaveRoutine("Fresh save created."));
        }

        public bool RestartActiveTerritory(string reason = "Active territory restarted.")
        {
            return BeginTransition(RestartActiveTerritoryRoutine(reason));
        }

        private bool BeginTransition(IEnumerator routine)
        {
            if (IsTransitioning)
                return Fail("An expedition transition is already running.");

            LastFailureReason = string.Empty;
            transitionCoroutine = StartCoroutine(routine);
            return true;
        }

        private IEnumerator TravelRoutine(string territoryId)
        {
            IsTransitioning = true;
            CancelCurrentEncounter("Territory travel started.");
            yield return WaitForCleanupFrames();

            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.TrySetActiveTerritory(territoryId))
            {
                RestartWaveRuntime();
                FinishWithFailure("The active territory could not be changed.");
                yield break;
            }

            HeroSelectionManager.Instance?.ClearSelection();
            ArmyManager.Instance?.RefreshFromSave("TerritoryTravel");
            yield return null;
            if (!RestartWaveRuntime())
            {
                FinishWithFailure("WaveManager could not restart the selected territory.");
                yield break;
            }

            FinishSuccess($"Travel completed: {manager.ActiveTerritory.DisplayName}.");
        }

        private IEnumerator RebuildFromCurrentSaveRoutine(string successMessage)
        {
            IsTransitioning = true;
            CancelCurrentEncounter("Save runtime rebuild started.");
            HeroSelectionManager.Instance?.ClearSelection();
            // The new save replaces the entire roster, including an empty first-run army.
            ArmyManager.Instance?.RefreshFromSave("SaveRebuilt");
            yield return WaitForCleanupFrames();

            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.ReloadFromCurrentSave())
            {
                FinishWithFailure("Territory runtime could not be rebuilt from the current save.");
                yield break;
            }

            yield return null;
            if (!RestartWaveRuntime())
            {
                FinishWithFailure("WaveManager could not restart after rebuilding the save runtime.");
                yield break;
            }

            FinishSuccess(successMessage);
        }

        private IEnumerator RestartActiveTerritoryRoutine(string successMessage)
        {
            IsTransitioning = true;
            CancelCurrentEncounter("Active territory restart started.");
            yield return WaitForCleanupFrames();

            if (!RestartWaveRuntime())
            {
                FinishWithFailure("WaveManager could not restart the active territory.");
                yield break;
            }

            FinishSuccess(successMessage);
        }

        private IEnumerator WaitForCleanupFrames()
        {
            int frames = Mathf.Max(0, cleanupFramesBeforeRestart);
            for (int i = 0; i < frames; i++)
                yield return null;
        }

        private static void CancelCurrentEncounter(string reason)
        {
            EncounterDirector.Instance?.CancelCurrentEncounter(reason);
        }

        private bool RestartWaveRuntime()
        {
            WaveManager waveManager = FindFirstObjectByType<WaveManager>();
            return waveManager != null && waveManager.RestartFromActiveTerritory();
        }

        private bool Fail(string reason)
        {
            LastFailureReason = reason;
            Debug.LogWarning($"[ExpeditionRuntimeManager] {reason}", this);
            return false;
        }

        private void FinishWithFailure(string reason)
        {
            IsTransitioning = false;
            transitionCoroutine = null;
            Fail(reason);
        }

        private void FinishSuccess(string message)
        {
            IsTransitioning = false;
            transitionCoroutine = null;
            LastFailureReason = string.Empty;

            if (logTransitions)
                Debug.Log($"[ExpeditionRuntimeManager] {message}", this);
        }

        private void OnDestroy()
        {
            if (transitionCoroutine != null)
                StopCoroutine(transitionCoroutine);

            if (Instance == this)
                Instance = null;
        }
    }
}
