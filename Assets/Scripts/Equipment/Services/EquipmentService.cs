using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Services
{
    /// <summary>Owns hero loadout mutations and validates equipment assignments.</summary>
    public sealed class EquipmentService : MonoBehaviour
    {
        public static EquipmentService Instance { get; private set; }

        [Header("Data")]
        [SerializeField] private EquipmentDatabase equipmentDatabase;

        public EquipmentDatabase Database => equipmentDatabase;

        private SaveData CurrentSave => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (equipmentDatabase == null)
                Debug.LogError("[EquipmentService] EquipmentDatabase is not assigned.", this);
        }

        public bool Equip(string heroId, string instanceId)
        {
            if (!TryGetContext(heroId, instanceId, out SaveData save, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return false;

            EquipmentSaveData equipmentSave = save.Equipment;
            HeroEquipmentData loadout = equipmentSave.GetOrCreateHeroLoadout(heroId);
            string previousInstanceId = loadout.GetEquippedInstanceId(definition.Slot);

            if (previousInstanceId == instanceId)
                return true;

            RemoveInstanceFromLoadouts(equipmentSave, instanceId, loadout.TerritoryId);
            SetSlot(loadout, definition.Slot, instanceId);

            PersistAndNotify(heroId, definition.Slot, previousInstanceId, instanceId, "Equip");
            return true;
        }

        public bool Unequip(string heroId, EquipmentSlot slot)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId) || slot == EquipmentSlot.None)
                return false;

            save.EnsureDefaults();
            HeroEquipmentData loadout = save.Equipment.GetHeroLoadout(heroId);
            if (loadout == null) return false;

            string previousInstanceId = loadout.GetEquippedInstanceId(slot);
            if (string.IsNullOrWhiteSpace(previousInstanceId)) return false;

            RemoveSlot(loadout, slot);
            PersistAndNotify(heroId, slot, previousInstanceId, string.Empty, "Unequip");
            return true;
        }

        public EquipmentInstanceData GetEquippedItem(string heroId, EquipmentSlot slot)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId) || slot == EquipmentSlot.None)
                return null;

            save.EnsureDefaults();
            HeroEquipmentData loadout = save.Equipment.GetHeroLoadout(heroId);
            string instanceId = loadout?.GetEquippedInstanceId(slot);
            return save.Equipment.GetInstance(instanceId);
        }

        public string GetEquippedHeroId(string instanceId, string targetHeroId = null)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(instanceId))
                return null;

            save.EnsureDefaults();
            foreach (HeroEquipmentData loadout in save.Equipment.HeroLoadouts)
            {
                if (loadout != null && loadout.TerritoryId == save.Equipment.ScopeFor(targetHeroId) &&
                    loadout.ContainsInstance(instanceId))
                    return loadout.HeroId;
            }

            return null;
        }

        public IReadOnlyList<EquippedEquipmentSlotData> GetLoadout(string heroId)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId))
                return System.Array.Empty<EquippedEquipmentSlotData>();

            save.EnsureDefaults();
            HeroEquipmentData loadout = save.Equipment.GetOrCreateHeroLoadout(heroId);
            return loadout.Slots;
        }

        private bool TryGetContext(
            string heroId,
            string instanceId,
            out SaveData save,
            out EquipmentInstanceData item,
            out EquipmentDefinition definition)
        {
            save = CurrentSave;
            item = null;
            definition = null;

            if (save == null || string.IsNullOrWhiteSpace(heroId) || string.IsNullOrWhiteSpace(instanceId))
                return false;

            save.EnsureDefaults();
            if (heroId != PlayerProfileData.EquipmentOwner && !save.UnlockedHeroes.Contains(heroId))
            {
                Debug.LogWarning($"[EquipmentService] Hero is not unlocked: {heroId}", this);
                return false;
            }

            item = save.Equipment.GetInstance(instanceId);
            if (item == null) return false;

            definition = equipmentDatabase != null ? equipmentDatabase.GetById(item.DefinitionId) : null;
            if (definition == null || definition.Slot == EquipmentSlot.None)
            {
                Debug.LogWarning($"[EquipmentService] Definition is missing or has an invalid slot: {item.DefinitionId}", this);
                return false;
            }

            return true;
        }

        private static void SetSlot(HeroEquipmentData loadout, EquipmentSlot slot, string instanceId)
        {
            RemoveSlot(loadout, slot);
            loadout.Slots.Add(new EquippedEquipmentSlotData { Slot = slot, InstanceId = instanceId });
        }

        private static void RemoveSlot(HeroEquipmentData loadout, EquipmentSlot slot)
        {
            for (int index = loadout.Slots.Count - 1; index >= 0; index--)
            {
                if (loadout.Slots[index] != null && loadout.Slots[index].Slot == slot)
                    loadout.Slots.RemoveAt(index);
            }
        }

        private static void RemoveInstanceFromLoadouts(EquipmentSaveData equipmentSave, string instanceId, string territoryId)
        {
            foreach (HeroEquipmentData loadout in equipmentSave.HeroLoadouts)
            {
                if (loadout == null || loadout.TerritoryId != territoryId) continue;
                for (int index = loadout.Slots.Count - 1; index >= 0; index--)
                {
                    if (loadout.Slots[index] != null && loadout.Slots[index].InstanceId == instanceId)
                        loadout.Slots.RemoveAt(index);
                }
            }
        }

        private void PersistAndNotify(
            string heroId,
            EquipmentSlot slot,
            string previousInstanceId,
            string currentInstanceId,
            string reason)
        {
            SaveManager.Instance?.TrySave();
            EventBus.Publish(new EquipmentChangedEvent(heroId, slot, previousInstanceId, currentInstanceId, reason));
            EventBus.Publish(new HeroEquipmentChangedEvent(heroId, reason));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
