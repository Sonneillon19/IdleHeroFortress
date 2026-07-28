using System;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment.Affixes;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge
{
    public sealed class ForgeSystem : MonoBehaviour
    {
        public static ForgeSystem Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private ForgeSettings settings;
        [SerializeField] private ForgeRecipeDatabase recipeDatabase;

        [Header("Refinement")]
        [Min(0), SerializeField] private int refinementBaseGoldCost = 150;
        [Min(0), SerializeField] private int refinementBaseDustCost = 10;
        [Min(0), SerializeField] private int refinementGoldPerUse = 75;
        [Min(0), SerializeField] private int refinementDustPerUse = 5;

        public ForgeSettings Settings => settings;
        public ForgeRecipeDatabase RecipeDatabase => recipeDatabase;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (settings == null) Debug.LogError("[ForgeSystem] ForgeSettings is not assigned.", this);
            if (recipeDatabase == null) Debug.LogWarning("[ForgeSystem] ForgeRecipeDatabase is not assigned.", this);
        }

        public bool TryGetUpgradeCost(string instanceId, out int goldCost, out int dustCost)
        {
            goldCost = dustCost = 0;
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition)) return false;
            if (item.Level >= definition.MaxLevel || settings == null) return false;
            goldCost = settings.GetUpgradeGoldCost(item.Level, item.Rarity);
            dustCost = settings.GetUpgradeDustCost(item.Level, item.Rarity);
            return true;
        }

        public bool TryGetRefinementCost(string instanceId, out int goldCost, out int dustCost)
        {
            goldCost = dustCost = 0;
            EquipmentInstanceData item = InventoryService.Instance?.GetItem(instanceId);
            if (item == null || item.Affixes == null || item.Affixes.Count == 0) return false;
            goldCost = Mathf.Max(0, refinementBaseGoldCost + refinementGoldPerUse * item.RefinementCount);
            dustCost = Mathf.Max(0, refinementBaseDustCost + refinementDustPerUse * item.RefinementCount);
            return true;
        }

        public ForgeOperationResult Upgrade(string instanceId)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));
            if (settings == null || ResourceSystem.Instance == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.ServiceUnavailable, instanceId, "Forge services are not ready."));
            if (item.Level >= definition.MaxLevel)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.MaximumLevelReached, instanceId, "This item has reached its maximum level."));

            int goldCost = settings.GetUpgradeGoldCost(item.Level, item.Rarity);
            int dustCost = settings.GetUpgradeDustCost(item.Level, item.Rarity);
            if (!TrySpend(goldCost, dustCost, ForgeOperationType.Upgrade, instanceId, out ForgeOperationResult failure)) return failure;

            int previousLevel = Mathf.Max(1, item.Level);
            item.Level = Mathf.Min(definition.MaxLevel, previousLevel + 1);
            PersistItemMutation(item.InstanceId, "ForgeUpgrade");
            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Upgrade, item.InstanceId, previousLevel, item.Level, goldCost, dustCost, $"Upgraded to level {item.Level}."));
        }

        public ForgeOperationResult Salvage(string instanceId)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out _))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));
            if (InventoryService.Instance == null || ResourceSystem.Instance == null || settings == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.ServiceUnavailable, instanceId, "Forge services are not ready."));
            if (InventoryService.Instance.IsEquipped(instanceId))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.ItemEquipped, instanceId, "Equipped items cannot be salvaged."));
            if (item.IsLocked)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.ItemLocked, instanceId, "Locked items cannot be salvaged."));

            int dustReward = settings.GetSalvageDust(item.Level, item.Rarity);
            int goldReward = settings.GetSalvageGold(item.Level, item.Rarity);
            int previousLevel = item.Level;
            if (!InventoryService.Instance.Remove(instanceId, "ForgeSalvage"))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.PersistenceFailed, instanceId, "The item could not be removed."));
            if (dustReward > 0) ResourceSystem.Instance.Add(ResourceType.ForgeDust, dustReward);
            if (goldReward > 0) ResourceSystem.Instance.Add(ResourceType.Gold, goldReward);
            SaveManager.Instance?.TrySave();
            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Salvage, instanceId, previousLevel, 0, goldReward, dustReward, $"Salvaged for {dustReward} Forge Dust."));
        }

        public ForgeOperationResult Craft(string recipeId)
        {
            ForgeRecipeDefinition recipe = recipeDatabase != null ? recipeDatabase.GetById(recipeId) : null;
            if (recipe == null || !recipe.IsValid)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Craft, ForgeFailureReason.InvalidRecipe, string.Empty, "Forge recipe was not found."));
            if (InventoryService.Instance == null || ResourceSystem.Instance == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Craft, ForgeFailureReason.ServiceUnavailable, string.Empty, "Forge services are not ready."));
            if (!TrySpend(recipe.GoldCost, recipe.ForgeDustCost, ForgeOperationType.Craft, string.Empty, out ForgeOperationResult failure)) return failure;

            EquipmentFactory factory = new(InventoryService.Instance.RarityRuleSet);
            EquipmentInstance created = factory.Create(
                recipe.ResultDefinition,
                recipe.OverrideRarity ? recipe.ResultRarity : null,
                recipe.ResultLevel);

            if (InventoryService.Instance.GrantInstance(created, "ForgeCraft") == null)
            {
                Refund(recipe.GoldCost, recipe.ForgeDustCost);
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Craft, ForgeFailureReason.PersistenceFailed, string.Empty, "Crafted item could not be added to inventory."));
            }

            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Craft, created.InstanceId, 0, created.Level, recipe.GoldCost, recipe.ForgeDustCost, $"Crafted {recipe.DisplayName}."));
        }

        public ForgeOperationResult Refine(string instanceId, int affixIndex)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));
            if (item.Affixes == null || item.Affixes.Count == 0)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.NoAffixes, instanceId, "This item has no affixes to refine."));
            if (affixIndex < 0 || affixIndex >= item.Affixes.Count)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.InvalidAffix, instanceId, "Select a valid affix."));
            EquipmentAffixData affix = item.Affixes[affixIndex];
            EquipmentAffixDefinition definitionAffix = FindAffixDefinition(definition, affix.AffixId);
            if (definitionAffix == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.InvalidAffix, instanceId, "Affix definition was not found."));
            if (!TryGetRefinementCost(instanceId, out int goldCost, out int dustCost))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.InvalidAffix, instanceId, "Refinement cost is unavailable."));
            if (!TrySpend(goldCost, dustCost, ForgeOperationType.Refinement, instanceId, out ForgeOperationResult failure)) return failure;

            float previousValue = affix.Value;
            float lowerBound = Mathf.Clamp(previousValue, definitionAffix.MinimumValue, definitionAffix.MaximumValue);
            float rolled = UnityEngine.Random.Range(lowerBound, definitionAffix.MaximumValue);
            affix.Value = Mathf.Max(previousValue, rolled);
            item.RefinementCount++;
            PersistItemMutation(instanceId, "ForgeRefinement");
            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Refinement, instanceId, item.Level, item.Level, goldCost, dustCost, $"Refined {affix.StatType}: {previousValue:0.##} → {affix.Value:0.##}."));
        }

        private static EquipmentAffixDefinition FindAffixDefinition(EquipmentDefinition definition, string affixId)
        {
            if (definition == null || string.IsNullOrWhiteSpace(affixId)) return null;
            foreach (EquipmentAffixPoolEntry entry in definition.AffixPool)
                if (entry != null && entry.Definition != null && entry.Definition.AffixId == affixId) return entry.Definition;
            return null;
        }

        private bool TrySpend(int gold, int dust, ForgeOperationType operation, string instanceId, out ForgeOperationResult failure)
        {
            failure = default;
            if (ResourceSystem.Instance == null)
            {
                failure = Publish(ForgeOperationResult.Failed(operation, ForgeFailureReason.ServiceUnavailable, instanceId, "Resource system is not ready."));
                return false;
            }
            if (gold > 0 && !ResourceSystem.Instance.CanSpend(ResourceType.Gold, gold))
            {
                failure = Publish(ForgeOperationResult.Failed(operation, ForgeFailureReason.InsufficientGold, instanceId, "Not enough Gold."));
                return false;
            }
            if (dust > 0 && !ResourceSystem.Instance.CanSpend(ResourceType.ForgeDust, dust))
            {
                failure = Publish(ForgeOperationResult.Failed(operation, ForgeFailureReason.InsufficientForgeDust, instanceId, "Not enough Forge Dust."));
                return false;
            }
            if (gold > 0 && !ResourceSystem.Instance.TrySpend(ResourceType.Gold, gold))
            {
                failure = Publish(ForgeOperationResult.Failed(operation, ForgeFailureReason.InsufficientGold, instanceId, "Gold could not be spent."));
                return false;
            }
            if (dust > 0 && !ResourceSystem.Instance.TrySpend(ResourceType.ForgeDust, dust))
            {
                if (gold > 0) ResourceSystem.Instance.Add(ResourceType.Gold, gold);
                failure = Publish(ForgeOperationResult.Failed(operation, ForgeFailureReason.InsufficientForgeDust, instanceId, "Forge Dust could not be spent."));
                return false;
            }
            return true;
        }

        private static void Refund(int gold, int dust)
        {
            if (ResourceSystem.Instance == null) return;
            if (gold > 0) ResourceSystem.Instance.Add(ResourceType.Gold, gold);
            if (dust > 0) ResourceSystem.Instance.Add(ResourceType.ForgeDust, dust);
        }

        private bool TryGetContext(string instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition)
        {
            item = null; definition = null;
            if (string.IsNullOrWhiteSpace(instanceId) || InventoryService.Instance == null || EquipmentService.Instance == null || EquipmentService.Instance.Database == null) return false;
            item = InventoryService.Instance.GetItem(instanceId);
            if (item == null) return false;
            definition = EquipmentService.Instance.Database.GetById(item.DefinitionId);
            return definition != null;
        }

        private static void PersistItemMutation(string instanceId, string reason)
        {
            SaveManager.Instance?.TrySave();
            int count = InventoryService.Instance != null ? InventoryService.Instance.Count : 0;
            EventBus.Publish(new InventoryChangedEvent(instanceId, reason, count));
        }

        private static ForgeOperationResult Publish(ForgeOperationResult result)
        {
            EventBus.Publish(new ForgeOperationCompletedEvent(result));
            return result;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
