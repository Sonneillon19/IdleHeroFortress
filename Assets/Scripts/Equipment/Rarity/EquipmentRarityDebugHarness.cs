using IdleHeroFortress.Equipment.Services;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Rarity
{
    public sealed class EquipmentRarityDebugHarness : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition equipmentDefinition;
        [SerializeField] private EquipmentRarity rarity = EquipmentRarity.Rare;
        [SerializeField] private int seed = 12345;

        [ContextMenu("Grant Test Equipment")]
        private void GrantTestEquipment()
        {
            if (InventoryService.Instance == null || equipmentDefinition == null)
            {
                Debug.LogWarning("[EquipmentRarityDebugHarness] Missing InventoryService or EquipmentDefinition.", this);
                return;
            }

            var instance = InventoryService.Instance.Grant(equipmentDefinition, "RarityDebug", seed, rarity);
            Debug.Log(instance != null
                ? $"[EquipmentRarityDebugHarness] Granted {equipmentDefinition.DisplayName} as {rarity} with {instance.Affixes.Count} affixes."
                : "[EquipmentRarityDebugHarness] Grant failed.", this);
        }
    }
}
