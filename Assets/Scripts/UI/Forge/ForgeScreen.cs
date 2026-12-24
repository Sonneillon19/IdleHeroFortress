using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Equipment;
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
        [SerializeField] private Image[] tabBackgrounds;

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

        [Header("Craft")]
        [SerializeField] private Transform recipeContent;
        [SerializeField] private ForgeRecipeEntryUI recipeEntryPrefab;
        [SerializeField] private TMP_Text craftPreviewText;
        [SerializeField] private TMP_Text craftCostText;
        [SerializeField] private Button craftButton;
        [SerializeField] private TMP_Text emptyRecipesText;

        [Header("Refinement")]
        [SerializeField] private Transform affixContent;
        [SerializeField] private ForgeAffixEntryUI affixEntryPrefab;
        [SerializeField] private TMP_Text refinementCostText;
        [SerializeField] private TMP_Text refinementInfoText;
        [SerializeField] private Button refinementButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text resultMessageText;

        private readonly List<ForgeInventoryEntryUI> entries = new();
        private readonly List<ForgeRecipeEntryUI> recipeEntries = new();
        private readonly List<ForgeAffixEntryUI> affixEntries = new();
        private readonly ForgeViewModel viewModel = new();
        private ScrollRect affixScroll;

        protected override void OnInitialize()
        {
            EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Subscribe<ResourceChangedEvent>(HandleResourceChanged);
            EventBus.Subscribe<ForgeOperationCompletedEvent>(HandleForgeOperationCompleted);
            if (upgradeButton != null) upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            if (salvageButton != null) salvageButton.onClick.AddListener(HandleSalvageClicked);
            if (craftButton != null) craftButton.onClick.AddListener(HandleCraftClicked);
            if (refinementButton != null) refinementButton.onClick.AddListener(HandleRefinementClicked);

            if (affixContent != null)
            {
                affixScroll = affixContent.GetComponentInParent<ScrollRect>(true);
                var layout = affixContent.GetComponent<VerticalLayoutGroup>() ??
                    affixContent.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 8f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                var fitter = affixContent.GetComponent<ContentSizeFitter>() ??
                    affixContent.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }

        protected override void OnOpen()
        {
            ShowUpgradeTab();
            resultMessageText?.SetText(string.Empty);
        }

        protected override void OnRefresh()
        {
            if (titleText != null) titleText.text = "Forja";
            RefreshResources();
            ValidateSelection();
            RebuildInventory();
            RebuildRecipes();
            RefreshSelectionPanel();
            RefreshCraftPanel();
            RefreshRefinementPanel();
        }

        public void ShowUpgradeTab() { viewModel.SelectOperation(ForgeOperationType.Upgrade); SetTabRoots(true, false, false, false); Refresh(); }
        public void ShowSalvageTab() { viewModel.SelectOperation(ForgeOperationType.Salvage); SetTabRoots(false, true, false, false); Refresh(); }
        public void ShowCraftTab() { viewModel.SelectOperation(ForgeOperationType.Craft); SetTabRoots(false, false, true, false); Refresh(); }
        public void ShowRefinementTab() { viewModel.SelectOperation(ForgeOperationType.Refinement); SetTabRoots(false, false, false, true); Refresh(); }

        private void SetTabRoots(bool upgrade, bool salvage, bool craft, bool refinement)
        {
            if (upgradeTabRoot != null) upgradeTabRoot.SetActive(upgrade);
            if (salvageTabRoot != null) salvageTabRoot.SetActive(salvage);
            if (craftTabRoot != null) craftTabRoot.SetActive(craft);
            if (refinementTabRoot != null) refinementTabRoot.SetActive(refinement);

            if (tabBackgrounds == null)
                return;

            int active = upgrade ? 0 : salvage ? 1 : craft ? 2 : 3;
            for (int i = 0; i < tabBackgrounds.Length; i++)
            {
                Image background = tabBackgrounds[i];
                if (background == null)
                    continue;

                bool selected = i == active;
                background.color = selected ? new Color32(255, 197, 94, 255) : new Color32(72, 103, 126, 255);
                TMP_Text label = background.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.color = selected ? new Color32(45, 35, 24, 255) : new Color32(255, 240, 212, 255);
                    label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void RebuildInventory()
        {
            ClearEntries(entries);
            InventoryService inventory = InventoryService.Instance;
            EquipmentService equipment = EquipmentService.Instance;
            if (inventory == null || equipment?.Database == null) return;
            IReadOnlyList<EquipmentInstanceData> items = inventory.GetAllItems();
            if (emptyInventoryText != null) emptyInventoryText.gameObject.SetActive(items.Count == 0);
            if (inventoryContent == null || inventoryEntryPrefab == null) return;
            foreach (EquipmentInstanceData item in items)
            {
                if (item == null) continue;
                EquipmentDefinition definition = equipment.Database.GetById(item.DefinitionId);
                ForgeInventoryEntryUI entry = Instantiate(inventoryEntryPrefab, inventoryContent);
                entry.gameObject.SetActive(true);
                entry.Bind(item, definition, inventory.IsEquipped(item.InstanceId), item.InstanceId == viewModel.SelectedInstanceId, HandleItemSelected);
                entries.Add(entry);
            }
        }

        private void RebuildRecipes()
        {
            ClearEntries(recipeEntries);
            ForgeRecipeDatabase database = ForgeSystem.Instance?.RecipeDatabase;
            int validCount = 0;
            if (database != null && recipeContent != null && recipeEntryPrefab != null)
            {
                foreach (ForgeRecipeDefinition recipe in database.Recipes)
                {
                    if (recipe == null || !recipe.IsValid) continue;
                    validCount++;
                    ForgeRecipeEntryUI entry = Instantiate(recipeEntryPrefab, recipeContent);
                    entry.gameObject.SetActive(true);
                    entry.Bind(recipe, recipe.RecipeId == viewModel.SelectedRecipeId, HandleRecipeSelected);
                    recipeEntries.Add(entry);
                }
            }
            if (emptyRecipesText != null) emptyRecipesText.gameObject.SetActive(validCount == 0);
        }

        private void RebuildAffixes(EquipmentInstanceData item)
        {
            foreach (ForgeAffixEntryUI entry in affixEntries)
                if (entry != null) entry.gameObject.SetActive(false);
            ClearEntries(affixEntries);

            bool refining = viewModel.ActiveOperation == ForgeOperationType.Refinement;
            GameObject tab = refining ? refinementTabRoot
                : viewModel.ActiveOperation == ForgeOperationType.Upgrade ? upgradeTabRoot : null;
            bool show = tab != null && affixEntryPrefab != null && item?.Affixes?.Count > 0;
            if (affixScroll == null)
                return;

            affixScroll.gameObject.SetActive(show);
            if (!show)
                return;

            if (affixScroll.transform.parent != tab.transform)
            {
                affixScroll.transform.SetParent(tab.transform, false);
                affixScroll.transform.SetSiblingIndex(1);
            }

            System.Action<int> selectAffix = refining ? HandleAffixSelected : null;
            for (int index = 0; index < item.Affixes.Count; index++)
            {
                if (item.Affixes[index] == null) continue;
                ForgeAffixEntryUI entry = Instantiate(affixEntryPrefab, affixContent);
                entry.gameObject.SetActive(true);
                entry.Bind(item.Affixes[index], index, refining && index == viewModel.SelectedAffixIndex, selectAffix);
                affixEntries.Add(entry);
            }
        }

        private static void ClearEntries<T>(List<T> list) where T : Component
        {
            foreach (T entry in list) if (entry != null) Destroy(entry.gameObject);
            list.Clear();
        }

        private void HandleItemSelected(string instanceId) { viewModel.SelectItem(instanceId); Refresh(); }
        private void HandleRecipeSelected(string recipeId) { viewModel.SelectRecipe(recipeId); Refresh(); }
        private void HandleAffixSelected(int index) { viewModel.SelectAffix(index); RefreshRefinementPanel(); RebuildAffixes(viewModel.GetSelectedItem()); }

        private void RefreshSelectionPanel()
        {
            EquipmentInstanceData item = viewModel.GetSelectedItem();
            EquipmentDefinition definition = item != null ? EquipmentService.Instance?.Database?.GetById(item.DefinitionId) : null;
            bool hasSelection = item != null && definition != null;
            if (selectedIcon != null) { selectedIcon.sprite = hasSelection ? definition.Icon : null; selectedIcon.enabled = selectedIcon.sprite != null; }
            if (selectedNameText != null) selectedNameText.text = hasSelection ? definition.DisplayName : "Select an item";
            if (selectedDetailsText != null) selectedDetailsText.text = hasSelection ? $"{item.Rarity} · {definition.Slot} · Level {item.Level}/{definition.MaxLevel}" : string.Empty;
            if (selectedStatsText != null) selectedStatsText.text = hasSelection ? BuildStatsText(definition, item) : string.Empty;
            RefreshUpgradePanel(item, definition);
            RefreshSalvagePanel(item);
            RebuildAffixes(item);
        }

        private void RefreshUpgradePanel(EquipmentInstanceData item, EquipmentDefinition definition)
        {
            int goldCost = 0, dustCost = 0;
            bool canQuery = item != null && definition != null && ForgeSystem.Instance != null;
            bool hasCost = canQuery && ForgeSystem.Instance.TryGetUpgradeCost(item.InstanceId, out goldCost, out dustCost);
            if (upgradeCostText != null)
                upgradeCostText.text = !canQuery ? "Select an item" : item.Level >= definition.MaxLevel ? "MAX LEVEL" : hasCost ? $"Cost: {goldCost:N0} Gold + {dustCost:N0} Forge Dust" : "Cost unavailable";
            if (upgradeButton != null) upgradeButton.interactable = hasCost;
        }

        private void RefreshSalvagePanel(EquipmentInstanceData item)
        {
            bool valid = item != null && ForgeSystem.Instance?.Settings != null;
            int dust = valid ? ForgeSystem.Instance.Settings.GetSalvageDust(item.Level, item.Rarity) : 0;
            int gold = valid ? ForgeSystem.Instance.Settings.GetSalvageGold(item.Level, item.Rarity) : 0;
            bool blocked = valid && (item.IsLocked || InventoryService.Instance.IsEquipped(item.InstanceId));
            if (salvageRewardText != null)
                salvageRewardText.text = !valid ? "Select an item" : blocked ? item.IsLocked ? "Unlock this item before salvaging." : "Unequip this item before salvaging." : $"Reward: {dust:N0} Forge Dust" + (gold > 0 ? $" + {gold:N0} Gold" : string.Empty);
            if (salvageButton != null) salvageButton.interactable = valid && !blocked;
        }

        private void RefreshCraftPanel()
        {
            ForgeRecipeDefinition recipe = viewModel.GetSelectedRecipe();
            if (craftPreviewText != null)
                craftPreviewText.text = recipe != null ? $"{recipe.DisplayName}\n{recipe.ResultDefinition.Slot} · {(recipe.OverrideRarity ? recipe.ResultRarity : recipe.ResultDefinition.BaseRarity)} · Lv. {recipe.ResultLevel}" : "Select a recipe";
            if (craftCostText != null)
                craftCostText.text = recipe != null ? $"Cost: {recipe.GoldCost:N0} Gold + {recipe.ForgeDustCost:N0} Forge Dust" : string.Empty;
            if (craftButton != null) craftButton.interactable = recipe != null && recipe.IsValid;
        }

        private void RefreshRefinementPanel()
        {
            EquipmentInstanceData item = viewModel.GetSelectedItem();
            bool hasAffix = item?.Affixes != null && viewModel.SelectedAffixIndex >= 0 && viewModel.SelectedAffixIndex < item.Affixes.Count;
            int gold = 0, dust = 0;
            bool hasCost = item != null && ForgeSystem.Instance != null && ForgeSystem.Instance.TryGetRefinementCost(item.InstanceId, out gold, out dust);
            if (refinementCostText != null) refinementCostText.text = hasCost ? $"Cost: {gold:N0} Gold + {dust:N0} Forge Dust" : "Select equipment with an affix";
            if (refinementInfoText != null) refinementInfoText.text = item == null ? "Select an item" : item.Affixes == null || item.Affixes.Count == 0 ? "This item has no affixes." : hasAffix ? "The affix type is preserved. Its value cannot become worse." : "Select an affix to refine.";
            if (refinementButton != null) refinementButton.interactable = hasAffix && hasCost;
        }

        private static string BuildStatsText(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            float bonus = ForgeSystem.Instance?.Settings != null ? ForgeSystem.Instance.Settings.BaseStatBonusPerLevel : 0.08f;
            float multiplier = 1f + Mathf.Max(0, item.Level - 1) * bonus;
            List<string> lines = new();
            foreach (EquipmentStatValue stat in definition.BaseStats)
                if (stat != null) lines.Add(EquipmentUIFormatter.FormatStat(stat.StatType, stat.Value * multiplier));

            string stats = string.Join("  ·  ", lines);
            int affixCount = item.Affixes?.Count ?? 0;
            return $"{stats}\n" + (affixCount > 0 ? $"Afijos: {affixCount}" : "Sin afijos");
        }

        private void HandleUpgradeClicked() => ForgeSystem.Instance?.Upgrade(viewModel.SelectedInstanceId);
        private void HandleSalvageClicked() => ForgeSystem.Instance?.Salvage(viewModel.SelectedInstanceId);
        private void HandleCraftClicked() => ForgeSystem.Instance?.Craft(viewModel.SelectedRecipeId);
        private void HandleRefinementClicked() => ForgeSystem.Instance?.Refine(viewModel.SelectedInstanceId, viewModel.SelectedAffixIndex);

        private void RefreshResources()
        {
            int gold = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.Gold) : 0;
            int dust = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.ForgeDust) : 0;
            if (goldText != null) goldText.text = $"Gold: {gold:N0}";
            if (forgeDustText != null) forgeDustText.text = $"Forge Dust: {dust:N0}";
        }

        private void ValidateSelection()
        {
            if (!string.IsNullOrWhiteSpace(viewModel.SelectedInstanceId) && (InventoryService.Instance == null || !InventoryService.Instance.Contains(viewModel.SelectedInstanceId))) viewModel.ClearItem();
            if (!string.IsNullOrWhiteSpace(viewModel.SelectedRecipeId) && ForgeSystem.Instance?.RecipeDatabase?.GetById(viewModel.SelectedRecipeId) == null) viewModel.SelectRecipe(string.Empty);
        }

        private void HandleInventoryChanged(InventoryChangedEvent _) { if (IsOpen) Refresh(); }
        private void HandleResourceChanged(ResourceChangedEvent _) { if (IsOpen) RefreshResources(); }
        private void HandleForgeOperationCompleted(ForgeOperationCompletedEvent eventData)
        {
            SetResult(eventData.Result.Message);
            if (eventData.Result.Success && eventData.Result.Operation == ForgeOperationType.Salvage) viewModel.ClearItem();
            if (eventData.Result.Success && eventData.Result.Operation == ForgeOperationType.Craft) viewModel.SelectItem(eventData.Result.InstanceId);
            if (IsOpen) Refresh();
        }

        private void SetResult(string message) { if (resultMessageText != null) resultMessageText.text = message ?? string.Empty; }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Unsubscribe<ResourceChangedEvent>(HandleResourceChanged);
            EventBus.Unsubscribe<ForgeOperationCompletedEvent>(HandleForgeOperationCompleted);
            if (upgradeButton != null) upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
            if (salvageButton != null) salvageButton.onClick.RemoveListener(HandleSalvageClicked);
            if (craftButton != null) craftButton.onClick.RemoveListener(HandleCraftClicked);
            if (refinementButton != null) refinementButton.onClick.RemoveListener(HandleRefinementClicked);
        }
    }
}
