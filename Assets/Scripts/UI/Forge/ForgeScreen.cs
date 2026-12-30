using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Save;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Framework;
using IdleHeroFortress.UI.Formatting;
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
        private GameObject fusionTabRoot;
        private Image fusionTab;
        private TMP_Text fusionInfo;
        private Button fusionButton;
        private Button cancelFusion;
        private TMP_Text fusionButtonLabel;
        private ForgeSystem.FusionPreview pendingFusion;
        private RewardAnimation fusionAnimation;
        internal bool ShowingFusion => fusionAnimation?.IsPlaying == true;

        protected override void OnInitialize()
        {
            EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Subscribe<ResourceChangedEvent>(HandleResourceChanged);
            EventBus.Subscribe<ForgeOperationCompletedEvent>(HandleForgeOperationCompleted);
            if (upgradeButton != null) upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            if (salvageButton != null) salvageButton.onClick.AddListener(HandleSalvageClicked);
            if (craftButton != null) craftButton.onClick.AddListener(HandleCraftClicked);
            if (refinementButton != null) refinementButton.onClick.AddListener(HandleRefinementClicked);
            CreateFusionControls();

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

        protected override void OnClose()
        {
            fusionAnimation?.Cancel();
        }

        public void ShowUpgradeTab() => ShowTab(ForgeOperationType.Upgrade);
        public void ShowSalvageTab() => ShowTab(ForgeOperationType.Salvage);
        public void ShowCraftTab() => ShowTab(ForgeOperationType.Craft);
        public void ShowRefinementTab() => ShowTab(ForgeOperationType.Refinement);

        private void ShowTab(ForgeOperationType operation)
        {
            pendingFusion = null;
            viewModel.SelectOperation(operation);
            if (upgradeTabRoot != null) upgradeTabRoot.SetActive(operation == ForgeOperationType.Upgrade);
            if (salvageTabRoot != null) salvageTabRoot.SetActive(operation == ForgeOperationType.Salvage);
            if (craftTabRoot != null) craftTabRoot.SetActive(operation == ForgeOperationType.Craft);
            if (refinementTabRoot != null) refinementTabRoot.SetActive(operation == ForgeOperationType.Refinement);
            if (fusionTabRoot != null) fusionTabRoot.SetActive(operation == ForgeOperationType.Fusion);
            SetResult(string.Empty);
            Refresh();

            if (tabBackgrounds == null)
                return;

            for (int i = 0; i < tabBackgrounds.Length; i++)
                StyleTab(tabBackgrounds[i], i == (int)operation - 1);
            StyleTab(fusionTab, operation == ForgeOperationType.Fusion);
        }

        private static void StyleTab(Image background, bool selected)
        {
            if (background == null) return;
            background.color = selected ? new Color32(255, 196, 71, 255) : new Color32(56, 89, 112, 255);
            TMP_Text label = background.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.color = selected ? new Color32(20, 36, 54, 255) : new Color32(255, 241, 214, 255);
                label.fontStyle = FontStyles.Bold;
            }
        }

        private void CreateFusionControls()
        {
            if (tabBackgrounds == null || tabBackgrounds.Length == 0 || tabBackgrounds[0] == null || upgradeTabRoot == null ||
                upgradeButton == null || upgradeCostText == null) return;
            Button source = tabBackgrounds[0].GetComponent<Button>();
            if (source == null) return;
            Button tab = CloneButton(source, source.transform.parent, "Fusionar", () => ShowTab(ForgeOperationType.Fusion));
            fusionTab = tab.image;
            fusionTabRoot = new GameObject("Fusion", typeof(RectTransform), typeof(VerticalLayoutGroup));
            fusionTabRoot.layer = gameObject.layer;
            var rect = (RectTransform)fusionTabRoot.transform;
            rect.SetParent(upgradeTabRoot.transform.parent, false);
            rect.sizeDelta = new Vector2(0, 406);
            var layout = fusionTabRoot.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            fusionInfo = Instantiate(upgradeCostText, rect);
            fusionInfo.rectTransform.sizeDelta = new Vector2(0, 240);
            fusionInfo.alignment = TextAlignmentOptions.Center;
            fusionInfo.richText = true;
            fusionInfo.overrideColorTags = false;
            fusionInfo.enableAutoSizing = true;
            fusionInfo.fontSizeMin = 20;
            fusionInfo.fontSizeMax = 28;
            fusionButton = CloneButton(upgradeButton, rect, "Fusionar", HandleFusion);
            fusionButtonLabel = fusionButton.GetComponentInChildren<TMP_Text>(true);
            cancelFusion = CloneButton(upgradeButton, rect, "Cancelar", () =>
            {
                pendingFusion = null;
                Refresh();
            });
            fusionTabRoot.SetActive(false);
        }

        private static Button CloneButton(Button source, Transform parent, string text, UnityEngine.Events.UnityAction action)
        {
            Button button = Instantiate(source, parent);
            button.name = text;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            button.GetComponentInChildren<TMP_Text>(true).text = text;
            return button;
        }

        private void RefreshFusion()
        {
            if (fusionTabRoot == null || viewModel.ActiveOperation != ForgeOperationType.Fusion) return;
            var forge = ForgeSystem.Instance;
            string message = "Forja no disponible.";
            ForgeSystem.FusionPreview preview = null;
            bool available = forge != null && forge.TryPreviewFusion(viewModel.SelectedInstanceId, out preview, out message);
            bool confirming = available && pendingFusion != null;
            fusionButton.interactable = available;
            cancelFusion.gameObject.SetActive(confirming);
            fusionButtonLabel.text = confirming ? "Confirmar 3 → 1" : "Fusionar";
            if (!available)
            {
                fusionInfo.text = message;
                return;
            }

            foreach (var entry in entries)
                entry.ShowFusionInput(System.Array.FindIndex(preview.Inputs, item => item.InstanceId == entry.InstanceId));

            string inputs = string.Join(" + ", System.Array.ConvertAll(preview.Inputs, item => $"Lv. {item.Level}"));
            string source = EquipmentUIFormatter.FormatRarity(preview.Inputs[0].Rarity);
            string target = EquipmentUIFormatter.FormatRarity(preview.ResultRarity);
            string result = $"<b>{source} → {target}</b> · Lv. {preview.ResultLevel}";
            string affixes = preview.Definition.AffixPool.Count == 0 ? "Sin afijos" : "Se generan nuevos afijos";
            fusionInfo.text = $"{inputs}\n{result}\nBase +{EquipmentInstanceData.FusionBonus(preview.ResultRank):P0}\n{affixes}\n" +
                (confirming ? "Se consumirán las tres piezas marcadas." : "3 piezas iguales de la misma rareza.");
        }

        private void HandleFusion()
        {
            if (pendingFusion == null)
            {
                ForgeSystem.Instance?.TryPreviewFusion(viewModel.SelectedInstanceId, out pendingFusion, out _);
                RefreshFusion();
                return;
            }
            var confirmed = pendingFusion;
            pendingFusion = null;
            var result = ForgeSystem.Instance?.Fuse(confirmed);
            if (result?.Success != true || !IsOpen) return;

            if (fusionAnimation == null)
            {
                fusionAnimation = new RewardAnimation(this, titleText);
                fusionAnimation.PrepareFusion();
            }
            string rarity = EquipmentUIFormatter.FormatRarity(confirmed.ResultRarity);
            fusionAnimation.PlayFusion(confirmed.Definition.Icon, $"{confirmed.Definition.DisplayName}\n{rarity}",
                RarityPalette.Text(confirmed.Inputs[0].Rarity), RarityPalette.Text(confirmed.ResultRarity));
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

        private void HandleItemSelected(string instanceId) { pendingFusion = null; viewModel.SelectItem(instanceId); Refresh(); }
        private void HandleRecipeSelected(string recipeId) { viewModel.SelectRecipe(recipeId); Refresh(); }
        private void HandleAffixSelected(int index) { viewModel.SelectAffix(index); RefreshRefinementPanel(); RebuildAffixes(viewModel.GetSelectedItem()); }

        private void RefreshSelectionPanel()
        {
            EquipmentInstanceData item = viewModel.GetSelectedItem();
            EquipmentDefinition definition = item != null ? EquipmentService.Instance?.Database?.GetById(item.DefinitionId) : null;
            bool hasSelection = item != null && definition != null;
            if (selectedIcon != null) { selectedIcon.sprite = hasSelection ? definition.Icon : null; selectedIcon.enabled = selectedIcon.sprite != null; }
            if (selectedNameText != null)
            {
                selectedNameText.text = hasSelection ? definition.DisplayName : "Elige una pieza";
                selectedNameText.color = hasSelection ? RarityPalette.Text(item.Rarity) : Color.white;
            }
            if (selectedDetailsText != null) selectedDetailsText.text = hasSelection ? $"{EquipmentUIFormatter.FormatRarity(item.Rarity)} · {definition.Slot} · Level {item.Level}/{definition.MaxLevel}" : string.Empty;
            if (selectedStatsText != null) selectedStatsText.text = hasSelection ? BuildStatsText(definition, item) : string.Empty;
            RefreshUpgradePanel(item, definition);
            RefreshSalvagePanel(item);
            RebuildAffixes(item);
            RefreshFusion();
        }

        private void RefreshUpgradePanel(EquipmentInstanceData item, EquipmentDefinition definition)
        {
            long goldCost = 0;
            int dustCost = 0;
            bool canQuery = item != null && definition != null && ForgeSystem.Instance != null;
            int count = canQuery ? UpgradeBatch.Count(item.Level, definition.MaxLevel, UpgradeBatch.Quantity) : 0;
            bool hasCost = canQuery && ForgeSystem.Instance.TryGetUpgradeCost(item.InstanceId, out goldCost, out dustCost, count);
            if (upgradeCostText != null)
                upgradeCostText.text = !canQuery ? "Elige una pieza" : count == 0 ? "Nivel máximo" :
                    hasCost ? $"x{count} · {ResourceAmountFormatter.FormatAmount(goldCost)} oro + {ResourceAmountFormatter.FormatAmount(dustCost)} polvo" : "Elige un lote menor";
            if (upgradeButton != null)
            {
                var label = upgradeButton.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = count > 0 ? $"Mejorar x{count}" : "Mejorar";
                upgradeButton.interactable = hasCost;
            }
        }

        private void RefreshSalvagePanel(EquipmentInstanceData item)
        {
            bool valid = item != null && ForgeSystem.Instance?.Settings != null;
            int dust = valid ? ForgeSystem.Instance.Settings.GetSalvageDust(item.Level, item.Rarity) : 0;
            int gold = valid ? ForgeSystem.Instance.Settings.GetSalvageGold(item.Level, item.Rarity) : 0;
            bool blocked = valid && (item.IsLocked || InventoryService.Instance.IsEquipped(item.InstanceId));
            if (salvageRewardText != null)
                salvageRewardText.text = !valid ? "Select an item" : blocked ? item.IsLocked ? "Unlock this item before salvaging." : "Unequip this item before salvaging." : $"Reward: {ResourceAmountFormatter.FormatAmount(dust)} Forge Dust" + (gold > 0 ? $" + {ResourceAmountFormatter.FormatAmount(gold)} Gold" : string.Empty);
            if (salvageButton != null) salvageButton.interactable = valid && !blocked;
        }

        private void RefreshCraftPanel()
        {
            ForgeRecipeDefinition recipe = viewModel.GetSelectedRecipe();
            if (craftPreviewText != null)
                craftPreviewText.text = recipe != null && recipe.IsValid
                    ? $"{recipe.DisplayName}\n{EquipmentUIFormatter.SlotLabel(recipe.ResultDefinition.Slot)} · {EquipmentUIFormatter.FormatRarity(recipe.OverrideRarity ? recipe.ResultRarity : recipe.ResultDefinition.BaseRarity)} · Nv. {recipe.ResultLevel}"
                    : "Elige una receta";
            if (craftCostText != null)
                craftCostText.text = recipe != null ? $"{ResourceAmountFormatter.FormatAmount(recipe.GoldCost)} oro + {ResourceAmountFormatter.FormatAmount(recipe.ForgeDustCost)} polvo de forja" : string.Empty;
            if (craftButton != null) craftButton.interactable = recipe != null && recipe.IsValid;
        }

        private void RefreshRefinementPanel()
        {
            EquipmentInstanceData item = viewModel.GetSelectedItem();
            bool hasAffix = item?.Affixes != null && viewModel.SelectedAffixIndex >= 0 && viewModel.SelectedAffixIndex < item.Affixes.Count;
            int gold = 0, dust = 0;
            bool hasCost = item != null && ForgeSystem.Instance != null && ForgeSystem.Instance.TryGetRefinementCost(item.InstanceId, out gold, out dust);
            if (refinementCostText != null) refinementCostText.text = hasCost ? $"Cost: {ResourceAmountFormatter.FormatAmount(gold)} Gold + {ResourceAmountFormatter.FormatAmount(dust)} Forge Dust" : "Select equipment with an affix";
            if (refinementInfoText != null) refinementInfoText.text = item == null ? "Select an item" : item.Affixes == null || item.Affixes.Count == 0 ? "This item has no affixes." : hasAffix ? "The affix type is preserved. Its value cannot become worse." : "Select an affix to refine.";
            if (refinementButton != null) refinementButton.interactable = hasAffix && hasCost;
        }

        private static string BuildStatsText(EquipmentDefinition definition, EquipmentInstanceData item)
        {
            float multiplier = EquipmentStatResolver.BaseStatMultiplier(item);
            List<string> lines = new();
            foreach (EquipmentStatValue stat in definition.BaseStats)
                if (stat != null) lines.Add(EquipmentUIFormatter.FormatStat(stat.StatType, stat.Value * multiplier));

            string stats = string.Join("  ·  ", lines);
            int affixCount = item.Affixes?.Count ?? 0;
            return $"{stats}\n" + (affixCount > 0 ? $"Afijos: {affixCount}" : "Sin afijos");
        }

        private void HandleUpgradeClicked() => ForgeSystem.Instance?.Upgrade(viewModel.SelectedInstanceId, UpgradeBatch.Quantity);
        private void HandleSalvageClicked() => ForgeSystem.Instance?.Salvage(viewModel.SelectedInstanceId);
        private void HandleCraftClicked() => ForgeSystem.Instance?.Craft(viewModel.SelectedRecipeId);
        private void HandleRefinementClicked() => ForgeSystem.Instance?.Refine(viewModel.SelectedInstanceId, viewModel.SelectedAffixIndex);

        private void RefreshResources()
        {
            long gold = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.Gold) : 0;
            long dust = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(ResourceType.ForgeDust) : 0;
            if (goldText != null) goldText.text = $"Oro: {ResourceAmountFormatter.FormatAmount(gold)}";
            if (forgeDustText != null) forgeDustText.text = $"Polvo: {ResourceAmountFormatter.FormatAmount(dust)}";
        }

        private void ValidateSelection()
        {
            if (!string.IsNullOrWhiteSpace(viewModel.SelectedInstanceId) && (InventoryService.Instance == null || !InventoryService.Instance.Contains(viewModel.SelectedInstanceId))) viewModel.ClearItem();
            if (!string.IsNullOrWhiteSpace(viewModel.SelectedRecipeId) && ForgeSystem.Instance?.RecipeDatabase?.GetById(viewModel.SelectedRecipeId) == null) viewModel.SelectRecipe(string.Empty);
        }

        private void HandleInventoryChanged(InventoryChangedEvent _) { pendingFusion = null; if (IsOpen) Refresh(); }
        private void HandleResourceChanged(ResourceChangedEvent _) { if (IsOpen) RefreshResources(); }
        private void HandleForgeOperationCompleted(ForgeOperationCompletedEvent eventData)
        {
            SetResult(eventData.Result.Message);
            if (eventData.Result.Success && eventData.Result.Operation == ForgeOperationType.Salvage) viewModel.ClearItem();
            if (eventData.Result.Success && (eventData.Result.Operation == ForgeOperationType.Craft ||
                eventData.Result.Operation == ForgeOperationType.Fusion)) viewModel.SelectItem(eventData.Result.InstanceId);
            if (IsOpen) Refresh();
        }

        private void SetResult(string message) { if (resultMessageText != null) resultMessageText.text = message ?? string.Empty; }

        private void OnDestroy()
        {
            fusionAnimation?.Destroy();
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
