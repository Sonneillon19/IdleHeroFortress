using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Services
{
    /// <summary>Temporary inspector-driven QA helper. Do not ship attached in production scenes.</summary>
    public sealed class EquipmentServiceDebugHarness : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition definitionToGrant;
        [SerializeField] private string heroId = "knight";
        [SerializeField] private string instanceId;

        [ContextMenu("Grant Selected Definition")]
        private void GrantSelectedDefinition()
        {
            var instance = InventoryService.Instance?.Grant(definitionToGrant, "DebugGrant");
            if (instance == null) return;
            instanceId = instance.InstanceId;
            Debug.Log($"[EquipmentDebug] Granted instance: {instanceId}", this);
        }

        [ContextMenu("Equip Instance To Hero")]
        private void EquipInstanceToHero()
        {
            bool result = EquipmentService.Instance != null && EquipmentService.Instance.Equip(heroId, instanceId);
            Debug.Log($"[EquipmentDebug] Equip result: {result}", this);
        }

        [ContextMenu("Unequip Definition Slot")]
        private void UnequipDefinitionSlot()
        {
            if (definitionToGrant == null || EquipmentService.Instance == null) return;
            bool result = EquipmentService.Instance.Unequip(heroId, definitionToGrant.Slot);
            Debug.Log($"[EquipmentDebug] Unequip result: {result}", this);
        }

        [ContextMenu("Log Inventory")]
        private void LogInventory()
        {
            if (InventoryService.Instance == null) return;
            foreach (EquipmentInstanceData item in InventoryService.Instance.GetAllItems())
                Debug.Log($"[EquipmentDebug] {item.InstanceId} | {item.DefinitionId} | Lv.{item.Level} | Locked={item.IsLocked}", this);
        }
    }
}
