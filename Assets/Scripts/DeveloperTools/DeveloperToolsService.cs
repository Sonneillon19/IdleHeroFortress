using System;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.DeveloperTools
{
    /// <summary>Development-only facade over real game systems.</summary>
    public sealed class DeveloperToolsService : MonoBehaviour
    {
        public static DeveloperToolsService Instance { get; private set; }

        [Header("Availability")]
        [SerializeField] private bool allowInEditor = true;
        [SerializeField] private bool allowInDevelopmentBuild = true;

        [Header("Content Databases")]
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private EquipmentDatabase equipmentDatabase;

        [Header("Logging")]
        [SerializeField] private bool logSuccessfulOperations = true;

        public bool IsAvailable
        {
            get
            {
#if UNITY_EDITOR
                if (allowInEditor) return true;
#endif
                return allowInDevelopmentBuild && Debug.isDebugBuild;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public IReadOnlyList<HeroDefinition> GetHeroes() => heroDatabase != null ? heroDatabase.Heroes : Array.Empty<HeroDefinition>();
        public IReadOnlyList<EquipmentDefinition> GetEquipmentDefinitions()
        {
            EquipmentDatabase database = equipmentDatabase != null ? equipmentDatabase : EquipmentService.Instance?.Database;
            return database != null ? database.EquipmentDefinitions : Array.Empty<EquipmentDefinition>();
        }
        public IReadOnlyList<TerritoryDefinition> GetTerritories()
        {
            TerritoryDatabase database = TerritoryManager.Instance?.Database;
            return database?.Territories ?? (IReadOnlyList<TerritoryDefinition>)Array.Empty<TerritoryDefinition>();
        }

        public bool IsHeroUnlocked(string heroId)
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            return save != null && save.UnlockedHeroes != null && save.UnlockedHeroes.Contains(heroId);
        }

        public int GetHeroLevel(string heroId)
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            HeroProgressData progress = save?.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        public DeveloperToolResult UnlockHero(string heroId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (string.IsNullOrWhiteSpace(heroId)) return DeveloperToolResult.Fail("HeroId is empty.");
            SaveData save = SaveManager.Instance?.CurrentSave;
            if (save == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            if (heroDatabase == null || heroDatabase.GetHeroById(heroId) == null) return DeveloperToolResult.Fail("Hero definition was not found.");
            save.EnsureDefaults();
            if (save.UnlockedHeroes.Contains(heroId)) return DeveloperToolResult.Ok("Hero is already unlocked.");
            save.UnlockedHeroes.Add(heroId);
            save.GetOrCreateHeroProgress(heroId);
            SaveManager.Instance.TrySave(logSuccess: false);
            EventBus.Publish(new HeroLevelChangedEvent(heroId, 1, 1, HeroProgressChangeReason.Developer));
            return Success($"Unlocked hero '{heroId}'.");
        }

        public DeveloperToolResult AddHeroLevels(string heroId, int levels)
        {
            if (levels <= 0) return DeveloperToolResult.Fail("Levels must be greater than zero.");
            return ChangeHeroLevel(heroId, GetHeroLevel(heroId) + levels);
        }

        public DeveloperToolResult SetHeroLevel(string heroId, int level) => ChangeHeroLevel(heroId, level);

        private DeveloperToolResult ChangeHeroLevel(string heroId, int level)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            SaveData save = SaveManager.Instance?.CurrentSave;
            if (save == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            if (!IsHeroUnlocked(heroId)) return DeveloperToolResult.Fail("Unlock the hero first.");
            HeroProgressData progress = save.GetOrCreateHeroProgress(heroId);
            if (progress == null) return DeveloperToolResult.Fail("Hero progress could not be created.");
            int previous = Mathf.Max(1, progress.Level);
            progress.Level = Mathf.Max(1, level);
            SaveManager.Instance.TrySave(logSuccess: false);
            EventBus.Publish(new HeroLevelChangedEvent(heroId, previous, progress.Level, HeroProgressChangeReason.Developer));
            return Success($"Set '{heroId}' to level {progress.Level:N0}.");
        }

        public DeveloperToolResult GenerateEquipment(string equipmentId, EquipmentRarity rarity, int level, int? affixSeed = null)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            InventoryService inventory = InventoryService.Instance;
            if (inventory == null) return DeveloperToolResult.Fail("InventoryService is unavailable.");
            EquipmentDatabase database = equipmentDatabase != null ? equipmentDatabase : EquipmentService.Instance?.Database;
            EquipmentDefinition definition = database?.GetById(equipmentId);
            if (definition == null) return DeveloperToolResult.Fail("Equipment definition was not found.");
            try
            {
                EquipmentFactory factory = new(inventory.RarityRuleSet);
                EquipmentInstance instance = factory.Create(definition, rarity, Mathf.Max(1, level), affixSeed);
                if (inventory.GrantInstance(instance, "DeveloperTools") == null)
                    return DeveloperToolResult.Fail("Equipment could not be added to inventory.");
                return Success($"Generated {definition.DisplayName} [{rarity}] Lv.{instance.Level}.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return DeveloperToolResult.Fail("Equipment generation failed. Check the Console.");
            }
        }

        public DeveloperToolResult RemoveEquipment(string instanceId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (InventoryService.Instance == null) return DeveloperToolResult.Fail("InventoryService is unavailable.");
            if (InventoryService.Instance.IsEquipped(instanceId)) return DeveloperToolResult.Fail("Unequip the item before deleting it.");
            return InventoryService.Instance.Remove(instanceId, "DeveloperTools")
                ? Success($"Removed equipment '{instanceId}'.")
                : DeveloperToolResult.Fail("Equipment was not found or could not be removed.");
        }

        public DeveloperToolResult AddResource(ResourceType resourceType, int amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (amount <= 0) return DeveloperToolResult.Fail("Amount must be greater than zero.");
            if (ResourceSystem.Instance == null) return DeveloperToolResult.Fail("ResourceSystem is unavailable.");
            ResourceSystem.Instance.Add(resourceType, amount); SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Added {amount:N0} {resourceType}.");
        }

        public DeveloperToolResult SetResource(ResourceType resourceType, int amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (ResourceSystem.Instance == null) return DeveloperToolResult.Fail("ResourceSystem is unavailable.");
            int safeAmount = Mathf.Max(0, amount); ResourceSystem.Instance.SetAmount(resourceType, safeAmount); SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Set {resourceType} to {safeAmount:N0}.");
        }

        public DeveloperToolResult UnlockTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.IsReady) return DeveloperToolResult.Fail("TerritoryManager is not ready.");
            if (manager.GetTerritory(territoryId) == null) return DeveloperToolResult.Fail("Territory definition was not found.");
            if (manager.IsUnlocked(territoryId)) return DeveloperToolResult.Ok("Territory is already unlocked.");
            return manager.TryUnlockTerritory(territoryId) ? Success($"Unlocked territory '{territoryId}'.") : DeveloperToolResult.Fail("The territory could not be unlocked.");
        }

        public DeveloperToolResult SetActiveTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("ExpeditionRuntimeManager is unavailable.");
            return runtime.TravelToTerritory(territoryId) ? Success($"Territory travel started for '{territoryId}'.") : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult AddActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (amount <= 0L) return DeveloperToolResult.Fail("Amount must be greater than zero.");
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null) return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");
            return system.AddActiveCurrencyForDebug(amount) ? Success($"Added {amount:N0} active-territory Prestige currency.") : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SetActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null) return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");
            long safeAmount = Math.Max(0L, amount);
            return system.SetActiveCurrencyForDebug(safeAmount) ? Success($"Set active-territory Prestige currency to {safeAmount:N0}.") : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SaveNow()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            return SaveManager.Instance != null && SaveManager.Instance.TrySave() ? Success("Save completed.") : DeveloperToolResult.Fail("Save failed. Check the Console.");
        }

        public DeveloperToolResult ReloadFromDisk()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (SaveManager.Instance == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            SaveManager.Instance.Load(); ResourceSystem.Instance?.EnsureResourceSaveData();
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("Save loaded, but ExpeditionRuntimeManager is unavailable.");
            return runtime.RebuildAfterSaveReload() ? Success("Save reloaded. Runtime rebuild started.") : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult CreateFreshSave()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (SaveManager.Instance == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            SaveManager.Instance.DeleteSave(); ResourceSystem.Instance?.EnsureResourceSaveData();
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("Fresh save created, but ExpeditionRuntimeManager is unavailable.");
            return runtime.RebuildAfterFreshSave() ? Success("Fresh save created. Active territory and waves are restarting.") : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        private bool TryBegin(out DeveloperToolResult failure)
        {
            if (!IsAvailable) { failure = DeveloperToolResult.Fail("Developer Tools are disabled in this build."); return false; }
            failure = default; return true;
        }

        private DeveloperToolResult Success(string message)
        {
            if (logSuccessfulOperations) Debug.Log($"[DeveloperTools] {message}", this);
            return DeveloperToolResult.Ok(message);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
