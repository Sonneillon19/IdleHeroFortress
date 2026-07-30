using System.Collections.Generic;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.DeveloperTools
{
    /// <summary>
    /// Development-only facade over the real game systems. UI code must call this
    /// service instead of editing SaveData directly.
    /// </summary>
    public sealed class DeveloperToolsService : MonoBehaviour
    {
        public static DeveloperToolsService Instance { get; private set; }

        [Header("Availability")]
        [SerializeField] private bool allowInEditor = true;
        [SerializeField] private bool allowInDevelopmentBuild = true;

        [Header("Logging")]
        [SerializeField] private bool logSuccessfulOperations = true;

        public bool IsAvailable
        {
            get
            {
#if UNITY_EDITOR
                if (allowInEditor)
                    return true;
#endif
                return allowInDevelopmentBuild && Debug.isDebugBuild;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public IReadOnlyList<TerritoryDefinition> GetTerritories()
        {
            TerritoryDatabase database = TerritoryManager.Instance?.Database;
            return database?.Territories ?? (IReadOnlyList<TerritoryDefinition>)System.Array.Empty<TerritoryDefinition>();
        }

        public DeveloperToolResult AddResource(ResourceType resourceType, int amount)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (amount <= 0)
                return DeveloperToolResult.Fail("Amount must be greater than zero.");
            if (ResourceSystem.Instance == null)
                return DeveloperToolResult.Fail("ResourceSystem is unavailable.");

            ResourceSystem.Instance.Add(resourceType, amount);
            SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Added {amount:N0} {resourceType}.");
        }

        public DeveloperToolResult SetResource(ResourceType resourceType, int amount)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (ResourceSystem.Instance == null)
                return DeveloperToolResult.Fail("ResourceSystem is unavailable.");

            int safeAmount = Mathf.Max(0, amount);
            ResourceSystem.Instance.SetAmount(resourceType, safeAmount);
            SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Set {resourceType} to {safeAmount:N0}.");
        }

        public DeveloperToolResult UnlockTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.IsReady)
                return DeveloperToolResult.Fail("TerritoryManager is not ready.");
            if (manager.GetTerritory(territoryId) == null)
                return DeveloperToolResult.Fail("Territory definition was not found.");
            if (manager.IsUnlocked(territoryId))
                return DeveloperToolResult.Ok("Territory is already unlocked.");

            return manager.TryUnlockTerritory(territoryId)
                ? Success($"Unlocked territory '{territoryId}'.")
                : DeveloperToolResult.Fail("The territory could not be unlocked.");
        }

        public DeveloperToolResult SetActiveTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.IsReady)
                return DeveloperToolResult.Fail("TerritoryManager is not ready.");

            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null)
                return DeveloperToolResult.Fail("ExpeditionRuntimeManager is unavailable.");

            return runtime.TravelToTerritory(territoryId)
                ? Success($"Territory travel started for '{territoryId}'.")
                : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult AddActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (amount <= 0L)
                return DeveloperToolResult.Fail("Amount must be greater than zero.");
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null)
                return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");

            return system.AddActiveCurrencyForDebug(amount)
                ? Success($"Added {amount:N0} active-territory Prestige currency.")
                : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SetActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null)
                return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");

            long safeAmount = System.Math.Max(0L, amount);
            return system.SetActiveCurrencyForDebug(safeAmount)
                ? Success($"Set active-territory Prestige currency to {safeAmount:N0}.")
                : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SaveNow()
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (SaveManager.Instance == null)
                return DeveloperToolResult.Fail("SaveManager is unavailable.");

            return SaveManager.Instance.TrySave()
                ? Success("Save completed.")
                : DeveloperToolResult.Fail("Save failed. Check the Console.");
        }

        public DeveloperToolResult ReloadFromDisk()
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (SaveManager.Instance == null)
                return DeveloperToolResult.Fail("SaveManager is unavailable.");

            SaveManager.Instance.Load();
            ResourceSystem.Instance?.EnsureResourceSaveData();

            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null)
                return DeveloperToolResult.Fail("Save loaded, but ExpeditionRuntimeManager is unavailable.");

            return runtime.RebuildAfterSaveReload()
                ? Success("Save reloaded. Runtime rebuild started.")
                : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult CreateFreshSave()
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (SaveManager.Instance == null)
                return DeveloperToolResult.Fail("SaveManager is unavailable.");

            SaveManager.Instance.DeleteSave();
            ResourceSystem.Instance?.EnsureResourceSaveData();

            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null)
                return DeveloperToolResult.Fail("Fresh save created, but ExpeditionRuntimeManager is unavailable.");

            return runtime.RebuildAfterFreshSave()
                ? Success("Fresh save created. Active territory and waves are restarting.")
                : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        private bool TryBegin(out DeveloperToolResult failure)
        {
            if (!IsAvailable)
            {
                failure = DeveloperToolResult.Fail("Developer Tools are disabled in this build.");
                return false;
            }

            failure = default;
            return true;
        }

        private DeveloperToolResult Success(string message)
        {
            if (logSuccessfulOperations)
                Debug.Log($"[DeveloperTools] {message}", this);
            return DeveloperToolResult.Ok(message);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
