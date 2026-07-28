using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Forge
{
    public sealed class ForgeScreen : UIScreen
    {
        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text forgeDustText;

        [Header("Tab Roots")]
        [SerializeField] private GameObject upgradeTabRoot;
        [SerializeField] private GameObject salvageTabRoot;
        [SerializeField] private GameObject craftTabRoot;
        [SerializeField] private GameObject refinementTabRoot;

        [Header("Shared Inventory")]
        [SerializeField] private Transform inventoryContent;
        [SerializeField] private ForgeInventoryEntryUI inventoryEntryPrefab;
        [SerializeField] private TMP_Text emptyInventoryText;

        [Header("Selection")]
        [SerializeField] private Image selectedIcon;
        [SerializeField] private TMP_Text selectedNameText;
        [SerializeField] private TMP_Text selectedDetailsText;
        [SerializeField] private TMP_Text selectedStatsText;

        [Header("Upgrade")]
        [SerializeField] private TMP_Text upgradeCostText;
        [SerializeField] private Button upgradeButton;

        [Header("Salvage")]
        [SerializeField] private TMP_Text salvageRewardText;
        [SerializeField] private Button salvageButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text resultMessageText;

        private readonly List<ForgeInventoryEntryUI> entries = new();
        private ForgeOperationType activeTab = ForgeOperationType.Upgrade;
        private string selectedInstanceId;

        protected override void OnInitialize()
        {
            EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Subscribe<ResourceChangedEvent>(HandleResourceChanged);
            EventBus.Subscribe<ForgeOperationCompletedEvent>(HandleForgeOperationCompleted);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            if (salvageButton != null)
                salvageButton.onClick.AddListener(HandleSalvageClicked);
        }

        protected override void OnOpen()
        {
            ShowUpgradeTab();
            resultMessageText?.SetText(string.Empty);
        }

        protected override void OnRefresh()
        {
            if (titleText != null)
                titleText.text = "Forge";

            RefreshResources();
            ValidateSelection();
            RebuildInventory();
            RefreshSelectionPanel();
        }

        public void ShowUpgradeTab()
        {
            activeTab = ForgeOperationType.Upgrade;
            SetTabRoots(true, false, false, false);
            Refresh();
        }

        public void ShowSalvageTab()
        {
            activeTab = ForgeOperationType.Salvage;
            SetTabRoots(false, true, false, false);
            Refresh();
        }

        public void ShowCraftTab()
        {
            activeTab = ForgeOperationType.Craft;
            SetTabRoots(false, false, true, false);
            SetResult("Craft will be enabled in Feature Pack 12B.");
        }

        public void ShowRefinementTab()
        {
            activeTab = ForgeOperationType.Refinement;
            SetTabRoots(false, false, false, true);
            SetResult("Refinement will be enabled in Feature Pack 12B.");
        }

        private void SetTabRoots(bool upgrade, bool salvage, bool craft, bool refinement)
        {
            if (upgradeTabRoot != null) upgradeTabRoot.SetActive(upgrade);
            if (salvageTabRoot != null) salvageTabRoot.SetActive(salvage);
            if (craftTabRoot != null) craftTabRoot.SetActive(craft);
            if (refinementTabRoot != null) refinementTabRoot.SetActive(refinement);
        }

        private void RebuildInventory()
        {
            foreach (ForgeInventoryEntryUI entry in entries)
            {
                if (entry != null)
                    Destroy(entry.gameObject);
            }
            entries.Clear();

            InventoryService inventory = InventoryService.Instance;
            EquipmentService equipment = EquipmentService.Instance;
            if (inventory == null || equipment == null || equipment.Database == null)
                return;

            IReadOnlyList<EquipmentInstanceData> items = inventory.GetAllItems();
            if (emptyInventoryText != null)
                emptyInventoryText.gameObject.SetActive(items.Count == 0);

            if (inventoryContent == null || inventoryEntryPrefab == null)
                return;

            foreach (EquipmentInstanceData item in items)
            {
                if (item == null)
                    continue;

                EquipmentDefinition definition = equipment.Database.GetById(item.DefinitionId);
                ForgeInventoryEntryUI entry = Instantiate(inventoryEntryPrefab, inventoryContent);
                entry.gameObject.SetActive(true);
                entry.Bind(item, definition, inventory.IsEquipped(item.InstanceId),
                    item.InstanceId == selectedInstanceId, HandleItemSelected);
                entries.Add(entry);
            }
        }

        private void HandleItemSelected(string instanceId)
        {
            selectedInstanceId = instanceId;
            Refresh();
        }

        private void RefreshSelectionPanel()
        {
            EquipmentInstanceData item = InventoryService.Instance?.GetItem(selectedInstanceId);
            EquipmentDefinition definition = item != null
                ? EquipmentService.Instance?.Database?.GetById(item.DefinitionId)
                : null;

            bool hasSelection = item != null && definition != null;
            if (selectedIcon != null)
            {
                selectedIcon.sprite = hasSelection ? definition.Icon : null;
                selectedIcon.enabled = selectedIcon.sprite != null;
            }
            if (selectedNameText != null)
                selectedNameText.text = hasSelection ? definition.DisplayName : "Select an item";
            if (selectedDetailsText != null)
                selectedDetailsText.text = hasSelection
                    ? $"{item.Rarity} · {definition.Slot} · Level {item.Level}/{definition.MaxLevel}"
                    : string.Empty;
            if (selectedStatsText != null)
                selectedStatsText.text = hasSelection ? BuildStatsText(definition, item.Level) : string.Empty;

            RefreshUpgradePanel(item, definition);
            RefreshSalvagePanel(item);
        }

        private void RefreshUpgradePanel(EquipmentInstanceData item, EquipmentDefinition definition)
        {
            bool canQuery = item != null && definition != null && ForgeSystem.Instance != null;

            int goldCost = 0;
            int dustCost = 0;
            bool hasCost = canQuery &&
                           ForgeSystem.Instance.TryGetUpgradeCost(
                               item.InstanceId,
                               out goldCost,
                               out dustCost);

            if (upgradeCostText != null)
            {
                upgradeCostText.text = !canQuery ? "Select an item"
                    : item.Level >= definition.MaxLevel ? "MAX LEVEL"
                    : hasCost ? $"Cost: {goldCost:N0} Gold + {dustCost:N0} Forge Dust"
                    : "Cost unavailable";
            }

            if (upgradeButton != null)
                upgradeButton.interactable = hasCost;
        }

        private void RefreshSalvagePanel(EquipmentInstanceData item)
        {
            bool valid = item != null && ForgeSystem.Instance != null && ForgeSystem.Instance.Settings != null;
            int dust = valid ? ForgeSystem.Instance.Settings.GetSalvageDust(item.Level, item.Rarity) : 0;
            int gold = valid ? ForgeSystem.Instance.Settings.GetSalvageGold(item.Level, item.Rarity) : 0;
            bool blocked = valid && (item.IsLocked || InventoryService.Instance.IsEquipped(item.InstanceId));

            if (salvageRewardText != null)
            {
                salvageRewardText.text = !valid ? "Select an item"
                    : blocked ? item.IsLocked ? "Unlock this item before salvaging." : "Unequip this item before salvaging."
                    : $"Reward: {dust:N0} Forge Dust" + (gold > 0 ? $" + {gold:N0} Gold" : string.Empty);
            }

            if (salvageButton != null)
                salvageButton.interactable = valid && !blocked;
        }

        private static string BuildStatsText(EquipmentDefinition definition, int level)
        {
            if (definition == null)
                return string.Empty;

            float bonus = ForgeSystem.Instance != null && ForgeSystem.Instance.Settings != null
                ? ForgeSystem.Instance.Settings.BaseStatBonusPerLevel
                : 0.08f;
            float multiplier = 1f + Mathf.Max(0, level - 1) * bonus;
            List<string> lines = new();
            foreach (EquipmentStatValue stat in definition.BaseStats)
            {
                if (stat != null)
                    lines.Add($"{stat.StatType}: {stat.Value * multiplier:0.##}");
            }
            return string.Join("\n", lines);
        }

        private void HandleUpgradeClicked()
        {
            ForgeSystem.Instance?.Upgrade(selectedInstanceId);
        }

        private void HandleSalvageClicked()
        {
            ForgeSystem.Instance?.Salvage(selectedInstanceId);
        }

        private void RefreshResources()
        {
            int gold = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.Gold) : 0;
            int dust = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.ForgeDust) : 0;
            if (goldText != null)
                goldText.text = $"Gold: {gold:N0}";
            if (forgeDustText != null)
                forgeDustText.text = $"Forge Dust: {dust:N0}";
        }

        private void ValidateSelection()
        {
            if (!string.IsNullOrWhiteSpace(selectedInstanceId) &&
                (InventoryService.Instance == null || !InventoryService.Instance.Contains(selectedInstanceId)))
                selectedInstanceId = string.Empty;
        }

        private void HandleInventoryChanged(InventoryChangedEvent _) { if (IsOpen) Refresh(); }
        private void HandleResourceChanged(ResourceChangedEvent _) { if (IsOpen) RefreshResources(); }

        private void HandleForgeOperationCompleted(ForgeOperationCompletedEvent eventData)
        {
            SetResult(eventData.Result.Message);
            if (eventData.Result.Success && eventData.Result.Operation == ForgeOperationType.Salvage)
                selectedInstanceId = string.Empty;
            if (IsOpen)
                Refresh();
        }

        private void SetResult(string message)
        {
            if (resultMessageText != null)
                resultMessageText.text = message ?? string.Empty;
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Unsubscribe<ResourceChangedEvent>(HandleResourceChanged);
            EventBus.Unsubscribe<ForgeOperationCompletedEvent>(HandleForgeOperationCompleted);
            if (upgradeButton != null) upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
            if (salvageButton != null) salvageButton.onClick.RemoveListener(HandleSalvageClicked);
        }
    }
}