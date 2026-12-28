using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment.Affixes;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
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

        internal sealed class FusionPreview
        {
            internal EquipmentDefinition Definition;
            internal EquipmentInstanceData[] Inputs;
            internal EquipmentRarity ResultRarity;
            internal int ResultLevel;
            internal int ResultRank;
        }

        internal bool TryPreviewFusion(string instanceId, out FusionPreview preview, out string message)
        {
            preview = null;
            if (!TryGetContext(instanceId, out var selected, out var definition))
            {
                message = "Elige una pieza del inventario.";
                return false;
            }

            InventoryService inventory = InventoryService.Instance;
            if (selected.IsLocked || inventory.IsEquipped(instanceId))
            {
                message = "Elige una pieza libre y desbloqueada.";
                return false;
            }

            EquipmentRarity next = selected.Rarity switch
            {
                EquipmentRarity.Common => EquipmentRarity.Uncommon,
                EquipmentRarity.Uncommon => EquipmentRarity.Rare,
                EquipmentRarity.Rare => EquipmentRarity.Epic,
                EquipmentRarity.Epic => EquipmentRarity.Legendary,
                EquipmentRarity.Legendary => EquipmentRarity.Mythic,
                _ => selected.Rarity
            };
            if (next == selected.Rarity)
            {
                message = "Esta pieza ya tiene la rareza máxima.";
                return false;
            }

            var copies = new List<EquipmentInstanceData>();
            foreach (var item in inventory.GetAllItems())
            {
                if (item == null || item.InstanceId == instanceId || item.DefinitionId != selected.DefinitionId ||
                    item.Rarity != selected.Rarity || item.IsLocked || inventory.IsEquipped(item.InstanceId))
                    continue;
                copies.Add(item);
            }

            if (copies.Count < 2)
            {
                message = $"Piezas disponibles: {copies.Count + 1}/3.\nNecesitas el mismo modelo y rareza.";
                return false;
            }

            copies.Sort((a, b) =>
            {
                int byLevel = a.Level.CompareTo(b.Level);
                if (byLevel != 0) return byLevel;
                int byRefinement = a.RefinementCount.CompareTo(b.RefinementCount);
                return byRefinement != 0 ? byRefinement : string.CompareOrdinal(a.InstanceId, b.InstanceId);
            });
            var inputs = new[] { selected, copies[0], copies[1] };
            int level = Mathf.Max(selected.Level, copies[0].Level, copies[1].Level);
            int rank = Mathf.Max(selected.FusionRank, copies[0].FusionRank, copies[1].FusionRank);
            preview = new FusionPreview
            {
                Definition = definition,
                Inputs = inputs,
                ResultRarity = next,
                ResultLevel = Mathf.Min(level, definition.MaxLevel),
                ResultRank = Mathf.Min(5, rank + 1)
            };
            message = string.Empty;
            return true;
        }

        internal ForgeOperationResult Fuse(FusionPreview confirmed)
        {
            string id = confirmed?.Inputs[0].InstanceId;
            if (!TryPreviewFusion(id, out var current, out string message))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Fusion, ForgeFailureReason.InsufficientCopies, id, message));

            if (current.ResultLevel != confirmed.ResultLevel || current.ResultRarity != confirmed.ResultRarity ||
                current.ResultRank != confirmed.ResultRank || !current.Inputs[1].Equals(confirmed.Inputs[1]) ||
                !current.Inputs[2].Equals(confirmed.Inputs[2]))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Fusion, ForgeFailureReason.InvalidInstance, id,
                    "El inventario cambió. Revisa las piezas y vuelve a confirmar."));

            InventoryService inventory = InventoryService.Instance;
            var result = new EquipmentFactory(inventory.RarityRuleSet)
                .Create(current.Definition, current.ResultRarity, current.ResultLevel).ToSaveData();
            result.FusionRank = current.ResultRank;
            if (!inventory.TryCommitFusion(current.Inputs, result))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Fusion, ForgeFailureReason.PersistenceFailed, id,
                    "No se pudo guardar la fusión. Conservas tus tres piezas."));

            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Fusion, result.InstanceId,
                current.Inputs[0].Level, result.Level, 0, 0, $"Fusión completada: {current.Definition.DisplayName} · {result.Rarity}."));
        }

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

        public bool TryGetUpgradeCost(string instanceId, out int goldCost, out int dustCost, int quantity = 1)
        {
            goldCost = dustCost = 0;
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition)) return false;
            int count = UpgradeBatch.Count(item.Level, definition.MaxLevel, quantity);
            if (count == 0 || settings == null) return false;
            long gold = UpgradeBatch.Total(item.Level, count, level => settings.GetUpgradeGoldCost(level, item.Rarity));
            long dust = UpgradeBatch.Total(item.Level, count, level => settings.GetUpgradeDustCost(level, item.Rarity));
            if (gold > int.MaxValue || dust > int.MaxValue) return false;
            goldCost = (int)gold;
            dustCost = (int)dust;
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

        public ForgeOperationResult Upgrade(string instanceId, int quantity = 1)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));
            if (settings == null || ResourceSystem.Instance == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.ServiceUnavailable, instanceId, "Forge services are not ready."));
            if (item.Level >= definition.MaxLevel)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.MaximumLevelReached, instanceId, "This item has reached its maximum level."));

            int count = UpgradeBatch.Count(item.Level, definition.MaxLevel, quantity);
            if (!TryGetUpgradeCost(instanceId, out int goldCost, out int dustCost, count))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.InsufficientGold, instanceId, "Selecciona un lote menor."));
            if (!TrySpend(goldCost, dustCost, ForgeOperationType.Upgrade, instanceId, out ForgeOperationResult failure)) return failure;

            int previousLevel = Mathf.Max(1, item.Level);
            item.Level = previousLevel + count;
            PersistItemMutation(item.InstanceId, "ForgeUpgrade");
            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Upgrade, item.InstanceId, previousLevel, item.Level, goldCost, dustCost, $"Mejorado al nivel {item.Level}."));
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
