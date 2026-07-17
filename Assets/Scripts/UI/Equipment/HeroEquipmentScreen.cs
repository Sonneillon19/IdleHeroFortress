using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;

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

        private readonly List<EquipmentInventoryEntryUI> spawnedEntries = new();
        private string heroId;
        private HeroDefinition heroDefinition;

        public string HeroId => heroId;

        protected override void OnInitialize()
        {
            EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
            EventBus.Subscribe<HeroEquipmentChangedEvent>(HandleHeroEquipmentChanged);
        }

        protected override void OnOpen()
        {
            ResolveHeroContextIfNeeded();
        }

        protected override void OnRefresh()
        {
            ResolveHeroContextIfNeeded();
            RefreshHeader();
            RefreshLoadout();
            RefreshInventory();
        }

        public bool SetHero(HeroDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.HeroId))
                return false;

            heroDefinition = definition;
            heroId = definition.HeroId;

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

            if (IsOpen)
                Refresh();

            return true;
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
                ? heroDefinition.HeroName
                : !string.IsNullOrWhiteSpace(heroId) ? heroId : "No Hero Selected";

            if (titleText != null)
                titleText.text = $"{displayName} Equipment";

            if (heroSummaryText != null)
                heroSummaryText.text = string.IsNullOrWhiteSpace(heroId)
                    ? "Select a hero in Barracks before opening Equipment."
                    : "Equip items from the inventory. Replacing an occupied slot returns the previous item to inventory.";

            int inventoryCount = InventoryService.Instance != null ? InventoryService.Instance.Count : 0;
            if (inventoryCountText != null)
                inventoryCountText.text = $"Inventory: {inventoryCount}";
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
            IReadOnlyList<EquipmentInstanceData> items = inventory != null
                ? inventory.GetAllItems()
                : System.Array.Empty<EquipmentInstanceData>();

            if (emptyInventoryText != null)
                emptyInventoryText.gameObject.SetActive(items.Count == 0);

            if (inventoryContent == null || inventoryEntryPrefab == null)
                return;

            foreach (EquipmentInstanceData item in items)
            {
                if (item == null)
                    continue;

                EquipmentDefinition definition = database != null ? database.GetById(item.DefinitionId) : null;
                bool equippedBySelected = IsEquippedByHero(item.InstanceId, heroId);
                bool equippedAnywhere = inventory != null && inventory.IsEquipped(item.InstanceId);

                EquipmentInventoryEntryUI entry = Instantiate(inventoryEntryPrefab, inventoryContent);
                entry.gameObject.SetActive(true);
                entry.Bind(item, definition, equippedBySelected, equippedAnywhere && !equippedBySelected, HandleEquipRequested);
                spawnedEntries.Add(entry);
            }
        }

        private static bool IsEquippedByHero(string instanceId, string selectedHeroId)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || string.IsNullOrWhiteSpace(selectedHeroId) || EquipmentService.Instance == null)
                return false;

            IReadOnlyList<EquippedEquipmentSlotData> loadout = EquipmentService.Instance.GetLoadout(selectedHeroId);
            foreach (EquippedEquipmentSlotData slot in loadout)
            {
                if (slot != null && slot.InstanceId == instanceId)
                    return true;
            }

            return false;
        }

        private void HandleEquipRequested(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(heroId) || EquipmentService.Instance == null)
                return;

            if (!EquipmentService.Instance.Equip(heroId, instanceId))
                Debug.LogWarning($"[HeroEquipmentScreen] Could not equip '{instanceId}' to '{heroId}'.", this);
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
            if (IsOpen && eventData.HeroId == heroId)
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
            ClearInventoryEntries();
        }
    }
}
