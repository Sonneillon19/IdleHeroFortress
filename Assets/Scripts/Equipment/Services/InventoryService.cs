using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Score;
using IdleHeroFortress.Equipment.Rarity;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Services
{
    /// <summary>Single source of truth for equipment instances owned by the player.</summary>
    public sealed class InventoryService : MonoBehaviour
    {
        public static InventoryService Instance { get; private set; }

        [Header("Rarity Rules")]
        [SerializeField] private EquipmentRarityRuleSet rarityRuleSet;
        [SerializeField] private EquipmentScoreSettings scoreSettings;
        public EquipmentRarityRuleSet RarityRuleSet => rarityRuleSet;
        public EquipmentScoreSettings ScoreSettings => scoreSettings;

        private EquipmentSaveData EquipmentSave
        {
            get
            {
                SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                if (save == null) return null;
                save.EnsureDefaults();
                return save.Equipment;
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

        public IReadOnlyList<EquipmentInstanceData> GetAllItems()
        {
            EquipmentSaveData data = EquipmentSave;
            return data != null ? data.Inventory : Array.Empty<EquipmentInstanceData>();
        }

        public int Count => EquipmentSave != null ? EquipmentSave.Inventory.Count : 0;

        public EquipmentInstanceData GetItem(string instanceId) => EquipmentSave?.GetInstance(instanceId);

        public int GetEquipmentScore(EquipmentInstanceData item, EquipmentDefinition definition)
        {
            return EquipmentScoreCalculator.Calculate(definition, item, scoreSettings, rarityRuleSet);
        }

        public EquipmentScoreBreakdown GetEquipmentScoreBreakdown(EquipmentInstanceData item, EquipmentDefinition definition)
        {
            return EquipmentScoreCalculator.CalculateBreakdown(definition, item, scoreSettings, rarityRuleSet);
        }

        public EquipmentInstance Grant(EquipmentDefinition definition, string reason = "Grant", int? affixSeed = null, EquipmentRarity? rarityOverride = null)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.EquipmentId))
            {
                Debug.LogWarning("[InventoryService] Cannot grant an invalid EquipmentDefinition.", this);
                return null;
            }

            EquipmentSaveData data = EquipmentSave;
            if (data == null)
            {
                Debug.LogWarning("[InventoryService] SaveManager is not ready.", this);
                return null;
            }

            EquipmentFactory factory = new(rarityRuleSet);
            EquipmentInstance instance = factory.Create(definition, rarityOverride, 1, affixSeed);
            data.Inventory.Add(instance.ToSaveData());
            PersistAndNotify(instance.InstanceId, reason);
            return instance;
        }

        public EquipmentInstance GrantInstance(EquipmentInstance instance, string reason = "Grant")
        {
            if (instance == null) return null;
            EquipmentSaveData data = EquipmentSave;
            if (data == null || data.GetInstance(instance.InstanceId) != null) return null;
            data.Inventory.Add(instance.ToSaveData());
            PersistAndNotify(instance.InstanceId, reason);
            return instance;
        }

        internal bool GrantFirstVictory(EquipmentInstance instance, string reason)
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save == null) return false;
            var item = instance.ToSaveData();
            if (!save.AddFirstVictoryEquipment(item)) return false;
            if (!manager.TrySave())
            {
                save.UndoFirstVictoryEquipment(item);
                return false;
            }
            EventBus.Publish(new InventoryChangedEvent(item.InstanceId, reason, Count));
            return true;
        }

        public bool Remove(string instanceId, string reason = "Remove")
        {
            EquipmentSaveData data = EquipmentSave;
            EquipmentInstanceData item = data?.GetInstance(instanceId);
            if (item == null) return false;

            if (data.IsEquipped(instanceId))
            {
                Debug.LogWarning($"[InventoryService] Equipped item cannot be removed: {instanceId}", this);
                return false;
            }

            bool removed = data.Inventory.Remove(item);
            if (removed) PersistAndNotify(instanceId, reason);
            return removed;
        }

        public bool SetLocked(string instanceId, bool isLocked)
        {
            EquipmentInstanceData item = EquipmentSave?.GetInstance(instanceId);
            if (item == null || item.IsLocked == isLocked) return false;

            item.IsLocked = isLocked;
            PersistAndNotify(instanceId, isLocked ? "Lock" : "Unlock");
            return true;
        }

        public bool Contains(string instanceId) => EquipmentSave?.GetInstance(instanceId) != null;
        public bool IsEquipped(string instanceId) => EquipmentSave != null && EquipmentSave.IsEquipped(instanceId);

        internal bool TryCommitFusion(IReadOnlyList<EquipmentInstanceData> inputs, EquipmentInstanceData output)
        {
            EquipmentSaveData data = EquipmentSave;
            if (data == null || inputs.Count != 3 || output == null || data.GetInstance(output.InstanceId) != null)
                return false;

            var next = new List<EquipmentInstanceData>(data.Inventory);
            foreach (EquipmentInstanceData item in inputs)
            {
                if (item == null || item.IsLocked || data.IsEquipped(item.InstanceId) || !next.Remove(item))
                    return false;
            }
            next.Add(output);

            var previous = data.Inventory;
            data.Inventory = next;
            if (SaveManager.Instance?.TrySave() != true)
            {
                data.Inventory = previous;
                return false;
            }

            EventBus.Publish(new InventoryChangedEvent(output.InstanceId, "ForgeFusion", next.Count));
            return true;
        }

        private void PersistAndNotify(string instanceId, string reason)
        {
            SaveManager.Instance?.TrySave();
            EventBus.Publish(new InventoryChangedEvent(instanceId, reason, Count));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
