using System;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Equipment.Recommendations;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Framework;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    public sealed class HeroEquipmentScreen : UIScreen
    {
        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text heroSummaryText;
        [SerializeField] private TMP_Text inventoryCountText;
        [SerializeField] private TMP_Text emptyInventoryText;

        [Header("Loadout")]
        [SerializeField] private List<HeroEquipmentSlotUI> loadoutSlots = new();

        [Header("Inventory")]
        [SerializeField] private Transform inventoryContent;
        [SerializeField] private EquipmentInventoryEntryUI inventoryEntryPrefab;
        [SerializeField] private TMP_Dropdown slotFilterDropdown;
        [SerializeField] private TMP_Dropdown rarityFilterDropdown;
        [SerializeField] private TMP_Dropdown sortDropdown;
        [SerializeField] private TMP_Text visibleCountText;
        [SerializeField] private TMP_Text upgradeSummaryText;

        [Header("Details")]
        [SerializeField] private EquipmentDetailsPanelUI detailsPanel;

        private readonly List<EquipmentInventoryEntryUI> spawnedEntries = new();
        private string heroId;
        private HeroDefinition heroDefinition;
        private string selectedInstanceId;
        private LayoutElement inventorySection;
        private ScrollRect screenScroll;

        public string HeroId => heroId;

        protected override void OnInitialize()
        {
            ConfigureDropdowns();
            ConfigureInventoryLayout();
            detailsPanel?.InitializeOverlay(transform);
            EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Subscribe<HeroEquipmentChangedEvent>(HandleHeroEquipmentChanged);
        }

        protected override void OnOpen()
        {
            ResolveHeroContextIfNeeded();
            if (screenScroll != null) screenScroll.verticalNormalizedPosition = 1f;
        }

        protected override void OnClose()
        {
            selectedInstanceId = null;
            detailsPanel?.ShowEmpty();
        }

        private void ConfigureInventoryLayout()
        {
            var list = inventoryContent?.GetComponentInParent<ScrollRect>(true);
            if (list == null) return;
            inventorySection = list.transform.parent.GetComponent<LayoutElement>();
            screenScroll = list.transform.parent.GetComponentInParent<ScrollRect>(true);
            // The outer view scrolls the loadout and inventory together.
            list.enabled = false;
            if (list.verticalScrollbar != null) list.verticalScrollbar.gameObject.SetActive(false);
            if (list.viewport != null)
            {
                list.viewport.anchorMin = Vector2.zero;
                list.viewport.anchorMax = Vector2.one;
                list.viewport.offsetMin = list.viewport.offsetMax = Vector2.zero;
            }
        }

        internal RectTransform GuideEquipButton(string instanceId)
        {
            var entry = spawnedEntries.Find(row => row.InstanceId == instanceId);
            if (entry == null) return null;
            return entry.EquipButton;
        }

        internal void ShowBootsForGuide()
        {
            SelectSlot(EquipmentSlot.Boots);
            RefreshInventory();
            if (screenScroll == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(screenScroll.content);
            screenScroll.verticalNormalizedPosition = 0f;
        }

        internal void SelectSlot(EquipmentSlot slot)
        {
            if (slotFilterDropdown == null) return;
            slotFilterDropdown.SetValueWithoutNotify((int)slot / 10);
            rarityFilterDropdown?.SetValueWithoutNotify(0);
            slotFilterDropdown.RefreshShownValue();
            rarityFilterDropdown?.RefreshShownValue();
        }

        protected override void OnRefresh()
        {
            ResolveHeroContextIfNeeded();
            RefreshHeader();
            RefreshLoadout();
            RefreshInventory();
            RefreshDetails();
        }

        public bool SetHero(HeroDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.HeroId))
                return false;

            if (heroId == PlayerProfileData.EquipmentOwner) SelectSlot(EquipmentSlot.None);
            heroDefinition = definition;
            heroId = definition.HeroId;
            selectedInstanceId = null;

            if (IsOpen)
                Refresh();

            return true;
        }

        public bool SetHero(string selectedHeroId, HeroDefinition definition = null)
        {
            if (string.IsNullOrWhiteSpace(selectedHeroId))
                return false;

            heroId = selectedHeroId;
            heroDefinition = definition;
            selectedInstanceId = null;

            if (IsOpen)
                Refresh();

            return true;
        }

        private void ConfigureDropdowns()
        {
            ConfigureDropdown(slotFilterDropdown, new[] { "Todas", "Arma", "Casco", "Armadura", "Guantes", "Botas", "Accesorio" });
            ConfigureDropdown(rarityFilterDropdown, new[] { "Todas", "Común", "Poco común", "Rara", "Épica", "Legendaria", "Mítica" });
            ConfigureDropdown(sortDropdown, new[] { "Mejoras", "Poder", "Rareza", "Pieza", "Nivel", "Nombre" });

            if (slotFilterDropdown != null)
                slotFilterDropdown.onValueChanged.AddListener(HandleFilterChanged);
            if (rarityFilterDropdown != null)
                rarityFilterDropdown.onValueChanged.AddListener(HandleFilterChanged);
            if (sortDropdown != null)
                sortDropdown.onValueChanged.AddListener(HandleFilterChanged);
        }

        private static void ConfigureDropdown(TMP_Dropdown dropdown, IReadOnlyList<string> options)
        {
            if (dropdown == null)
                return;

            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(options));
            dropdown.SetValueWithoutNotify(0);
            dropdown.RefreshShownValue();
        }

        private void ResolveHeroContextIfNeeded()
        {
            if (!string.IsNullOrWhiteSpace(heroId))
                return;

            HeroSelectionManager selection = HeroSelectionManager.Instance;
            if (selection == null)
                return;

            if (selection.SelectedHero != null)
            {
                heroId = selection.SelectedHero.HeroId;
                heroDefinition = selection.SelectedHero.Definition;
                return;
            }

            if (selection.SelectedHeroDefinition != null)
            {
                heroDefinition = selection.SelectedHeroDefinition;
                heroId = heroDefinition.HeroId;
            }
        }

        private void RefreshHeader()
        {
            string displayName = heroDefinition != null && !string.IsNullOrWhiteSpace(heroDefinition.HeroName)
                ? RarityPalette.HeroName(heroDefinition)
                : !string.IsNullOrWhiteSpace(heroId) ? heroId : "Sin héroe";

            if (heroId == PlayerProfileData.EquipmentOwner)
                displayName = SaveManager.Instance.CurrentSave.Profile.Name;

            if (titleText != null)
                titleText.text = $"Equipo · {displayName}";

            if (heroSummaryText != null)
                heroSummaryText.text = string.IsNullOrWhiteSpace(heroId)
                    ? "Elige un héroe en el Cuartel."
                    : "Toca una pieza para ver sus atributos.";

            int inventoryCount = InventoryService.Instance != null ? InventoryService.Instance.Count : 0;
            if (inventoryCountText != null)
                inventoryCountText.text = $"{inventoryCount} piezas";
        }

        private void RefreshLoadout()
        {
            EquipmentService service = EquipmentService.Instance;
            EquipmentDatabase database = service != null ? service.Database : null;

            foreach (HeroEquipmentSlotUI slotUI in loadoutSlots)
            {
                if (slotUI == null)
                    continue;

                EquipmentInstanceData item = service != null && !string.IsNullOrWhiteSpace(heroId)
                    ? service.GetEquippedItem(heroId, slotUI.Slot)
                    : null;

                EquipmentDefinition definition = item != null && database != null
                    ? database.GetById(item.DefinitionId)
                    : null;

                slotUI.Bind(item, definition, HandleUnequipRequested);
            }
        }

        private void RefreshInventory()
        {
            ClearInventoryEntries();

            InventoryService inventory = InventoryService.Instance;
            EquipmentService equipment = EquipmentService.Instance;
            EquipmentDatabase database = equipment != null ? equipment.Database : null;
            IReadOnlyList<EquipmentInstanceData> sourceItems = inventory != null
                ? inventory.GetAllItems()
                : Array.Empty<EquipmentInstanceData>();

            Dictionary<EquipmentSlot, string> bestUpgradeIds =
                EquipmentRecommendationService.FindBestUpgradeInstanceIds(
                    sourceItems,
                    heroId,
                    database,
                    inventory,
                    equipment);

            List<InventoryViewItem> visibleItems = BuildVisibleItems(
                sourceItems,
                database,
                inventory,
                equipment,
                bestUpgradeIds);

            if (upgradeSummaryText != null)
            {
                int upgradeCount = bestUpgradeIds.Count;
                upgradeSummaryText.text = upgradeCount == 0
                    ? "Sin mejoras disponibles"
                    : upgradeCount == 1 ? "1 mejora disponible" : $"{upgradeCount} mejoras disponibles";
            }

            if (emptyInventoryText != null)
            {
                emptyInventoryText.text = sourceItems.Count == 0 ? "Inventario vacío." : "Ninguna pieza coincide con los filtros.";
                emptyInventoryText.gameObject.SetActive(visibleItems.Count == 0);
            }

            if (visibleCountText != null)
                visibleCountText.text = $"{visibleItems.Count} / {sourceItems.Count}";

            if (inventoryContent == null || inventoryEntryPrefab == null)
                return;

            foreach (InventoryViewItem viewItem in visibleItems)
            {
                EquipmentInventoryEntryUI entry = Instantiate(inventoryEntryPrefab, inventoryContent);
                entry.gameObject.SetActive(true);
                entry.Bind(
                    viewItem.Item,
                    viewItem.Definition,
                    viewItem.OwnerHeroId == heroId,
                    viewItem.OwnerHeroId,
                    viewItem.Item.InstanceId == selectedInstanceId,
                    viewItem.Evaluation,
                    HandleEquipRequested,
                    HandleLockRequested,
                    HandleSelectionRequested);
                spawnedEntries.Add(entry);
            }
            if (inventorySection != null)
            {
                var rows = inventoryContent.GetComponent<VerticalLayoutGroup>();
                float height = inventoryEntryPrefab.GetComponent<LayoutElement>().preferredHeight;
                inventorySection.preferredHeight = 166 + Mathf.Max(112, visibleItems.Count * (height + rows.spacing));
            }
        }

        private List<InventoryViewItem> BuildVisibleItems(
            IReadOnlyList<EquipmentInstanceData> sourceItems,
            EquipmentDatabase database,
            InventoryService inventory,
            EquipmentService equipment,
            IReadOnlyDictionary<EquipmentSlot, string> bestUpgradeIds)
        {
            List<InventoryViewItem> result = new();
            EquipmentSlot selectedSlot = GetSelectedSlotFilter();
            EquipmentRarity? selectedRarity = GetSelectedRarityFilter();

            foreach (EquipmentInstanceData item in sourceItems)
            {
                if (item == null)
                    continue;

                EquipmentDefinition definition = database != null ? database.GetById(item.DefinitionId) : null;
                if (selectedSlot != EquipmentSlot.None && (definition == null || definition.Slot != selectedSlot))
                    continue;
                if (selectedRarity.HasValue && item.Rarity != selectedRarity.Value)
                    continue;

                string ownerHeroId = equipment != null ? equipment.GetEquippedHeroId(item.InstanceId, heroId) : null;
                EquipmentInstanceData equippedItem = definition != null && equipment != null && !string.IsNullOrWhiteSpace(heroId)
                    ? equipment.GetEquippedItem(heroId, definition.Slot)
                    : null;
                EquipmentDefinition equippedDefinition = equippedItem != null && database != null
                    ? database.GetById(equippedItem.DefinitionId)
                    : null;

                int candidateScore = EquipmentRecommendationService.GetScore(item, definition, inventory);
                int equippedScore = EquipmentRecommendationService.GetScore(equippedItem, equippedDefinition, inventory);
                bool isEquippedBySelectedHero = ownerHeroId == heroId;
                bool isBestRecommendation = definition != null &&
                    bestUpgradeIds != null &&
                    bestUpgradeIds.TryGetValue(definition.Slot, out string bestInstanceId) &&
                    bestInstanceId == item.InstanceId;

                EquipmentUpgradeEvaluation evaluation = new(
                    candidateScore,
                    equippedScore,
                    isEquippedBySelectedHero,
                    isBestRecommendation);

                result.Add(new InventoryViewItem(item, definition, ownerHeroId, evaluation));
            }

            result.Sort(CompareViewItems);
            return result;
        }

        private int CompareViewItems(InventoryViewItem left, InventoryViewItem right)
        {
            EquipmentInventorySortMode mode = sortDropdown != null
                ? (EquipmentInventorySortMode)Mathf.Clamp(sortDropdown.value, 0, 5)
                : EquipmentInventorySortMode.UpgradeDescending;

            int comparison;
            switch (mode)
            {
                case EquipmentInventorySortMode.UpgradeDescending:
                    comparison = right.Evaluation.IsBestRecommendation.CompareTo(left.Evaluation.IsBestRecommendation);
                    if (comparison != 0) return comparison;
                    comparison = right.Evaluation.IsUpgrade.CompareTo(left.Evaluation.IsUpgrade);
                    if (comparison != 0) return comparison;
                    comparison = right.Evaluation.ScoreDifference.CompareTo(left.Evaluation.ScoreDifference);
                    if (comparison != 0) return comparison;
                    comparison = right.Evaluation.CandidateScore.CompareTo(left.Evaluation.CandidateScore);
                    break;

                case EquipmentInventorySortMode.ScoreDescending:
                    comparison = GetScore(right).CompareTo(GetScore(left));
                    if (comparison != 0) return comparison;
                    comparison = right.Item.Rarity.CompareTo(left.Item.Rarity);
                    break;

                case EquipmentInventorySortMode.SlotThenRarity:
                    comparison = ((int)(left.Definition != null ? left.Definition.Slot : EquipmentSlot.None))
                        .CompareTo((int)(right.Definition != null ? right.Definition.Slot : EquipmentSlot.None));
                    if (comparison != 0) return comparison;
                    comparison = right.Item.Rarity.CompareTo(left.Item.Rarity);
                    break;

                case EquipmentInventorySortMode.LevelDescending:
                    comparison = right.Item.Level.CompareTo(left.Item.Level);
                    break;

                case EquipmentInventorySortMode.NameAscending:
                    comparison = string.Compare(
                        left.Definition != null ? left.Definition.DisplayName : left.Item.DefinitionId,
                        right.Definition != null ? right.Definition.DisplayName : right.Item.DefinitionId,
                        StringComparison.OrdinalIgnoreCase);
                    break;

                default:
                    comparison = right.Item.Rarity.CompareTo(left.Item.Rarity);
                    if (comparison != 0) return comparison;
                    comparison = right.Item.Level.CompareTo(left.Item.Level);
                    break;
            }

            if (comparison != 0) return comparison;
            return string.Compare(left.Item.InstanceId, right.Item.InstanceId, StringComparison.Ordinal);
        }


        private static int GetScore(InventoryViewItem viewItem)
        {
            InventoryService inventory = InventoryService.Instance;
            return inventory != null
                ? inventory.GetEquipmentScore(viewItem.Item, viewItem.Definition)
                : 0;
        }

        private EquipmentSlot GetSelectedSlotFilter()
        {
            int value = slotFilterDropdown != null ? slotFilterDropdown.value : 0;
            return value switch
            {
                1 => EquipmentSlot.Weapon,
                2 => EquipmentSlot.Helmet,
                3 => EquipmentSlot.Armor,
                4 => EquipmentSlot.Gloves,
                5 => EquipmentSlot.Boots,
                6 => EquipmentSlot.Accessory,
                _ => EquipmentSlot.None
            };
        }

        private EquipmentRarity? GetSelectedRarityFilter()
        {
            int value = rarityFilterDropdown != null ? rarityFilterDropdown.value : 0;
            return value switch
            {
                1 => EquipmentRarity.Common,
                2 => EquipmentRarity.Uncommon,
                3 => EquipmentRarity.Rare,
                4 => EquipmentRarity.Epic,
                5 => EquipmentRarity.Legendary,
                6 => EquipmentRarity.Mythic,
                _ => null
            };
        }

        private void HandleFilterChanged(int value)
        {
            if (IsOpen)
                RefreshInventory();
        }


        private void HandleSelectionRequested(string instanceId)
        {
            selectedInstanceId = instanceId;
            RefreshDetails();
        }

        private void RefreshDetails()
        {
            if (detailsPanel == null)
                return;

            if (string.IsNullOrWhiteSpace(selectedInstanceId) || InventoryService.Instance == null || EquipmentService.Instance == null)
            {
                detailsPanel.ShowEmpty(HandleDetailsClosed);
                return;
            }

            EquipmentInstanceData selectedItem = InventoryService.Instance.GetItem(selectedInstanceId);
            if (selectedItem == null)
            {
                selectedInstanceId = null;
                detailsPanel.ShowEmpty(HandleDetailsClosed);
                return;
            }

            EquipmentDatabase database = EquipmentService.Instance.Database;
            EquipmentDefinition selectedDefinition = database != null ? database.GetById(selectedItem.DefinitionId) : null;
            EquipmentInstanceData equippedItem = selectedDefinition != null && !string.IsNullOrWhiteSpace(heroId)
                ? EquipmentService.Instance.GetEquippedItem(heroId, selectedDefinition.Slot)
                : null;
            EquipmentDefinition equippedDefinition = equippedItem != null && database != null
                ? database.GetById(equippedItem.DefinitionId)
                : null;
            string ownerHeroId = EquipmentService.Instance.GetEquippedHeroId(selectedItem.InstanceId, heroId);

            detailsPanel.Bind(
                selectedItem,
                selectedDefinition,
                equippedItem,
                equippedDefinition,
                ownerHeroId,
                ownerHeroId == heroId,
                HandleEquipRequested,
                HandleLockRequested,
                HandleDetailsClosed);
        }

        private void HandleDetailsClosed()
        {
            selectedInstanceId = null;
            RefreshInventory();
            if (detailsPanel != null)
                detailsPanel.ShowEmpty(HandleDetailsClosed);
        }

        private void HandleEquipRequested(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(heroId) || EquipmentService.Instance == null)
                return;

            if (!EquipmentService.Instance.Equip(heroId, instanceId))
                Debug.LogWarning($"[HeroEquipmentScreen] Could not equip '{instanceId}' to '{heroId}'.", this);
        }

        private void HandleLockRequested(string instanceId, bool shouldLock)
        {
            if (InventoryService.Instance == null)
                return;

            InventoryService.Instance.SetLocked(instanceId, shouldLock);
        }

        private void HandleUnequipRequested(EquipmentSlot slot)
        {
            if (string.IsNullOrWhiteSpace(heroId) || EquipmentService.Instance == null)
                return;

            EquipmentService.Instance.Unequip(heroId, slot);
        }

        private void HandleInventoryChanged(InventoryChangedEvent eventData)
        {
            if (IsOpen)
                Refresh();
        }

        private void HandleHeroEquipmentChanged(HeroEquipmentChangedEvent eventData)
        {
            if (IsOpen)
                Refresh();
        }

        private void ClearInventoryEntries()
        {
            foreach (EquipmentInventoryEntryUI entry in spawnedEntries)
            {
                if (entry != null)
                    Destroy(entry.gameObject);
            }

            spawnedEntries.Clear();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Unsubscribe<HeroEquipmentChangedEvent>(HandleHeroEquipmentChanged);

            if (slotFilterDropdown != null)
                slotFilterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);
            if (rarityFilterDropdown != null)
                rarityFilterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);
            if (sortDropdown != null)
                sortDropdown.onValueChanged.RemoveListener(HandleFilterChanged);

            ClearInventoryEntries();
        }

        private sealed class InventoryViewItem
        {
            public EquipmentInstanceData Item { get; }
            public EquipmentDefinition Definition { get; }
            public string OwnerHeroId { get; }
            public EquipmentUpgradeEvaluation Evaluation { get; }

            public InventoryViewItem(
                EquipmentInstanceData item,
                EquipmentDefinition definition,
                string ownerHeroId,
                EquipmentUpgradeEvaluation evaluation)
            {
                Item = item;
                Definition = definition;
                OwnerHeroId = ownerHeroId;
                Evaluation = evaluation;
            }
        }
    }
}
