using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment.Services;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge
{
    public sealed class ForgeDebugHarness : MonoBehaviour
    {
        [SerializeField] private string instanceId;
        [Min(1)] [SerializeField] private int debugGold = 10000;
        [Min(1)] [SerializeField] private int debugForgeDust = 1000;

        [ContextMenu("Forge Debug/Add Test Resources")]
        private void AddTestResources()
        {
            ResourceSystem.Instance?.Add(ResourceType.Gold, debugGold);
            ResourceSystem.Instance?.Add(ResourceType.ForgeDust, debugForgeDust);
        }

        [ContextMenu("Forge Debug/Use First Inventory Item")]
        private void UseFirstInventoryItem()
        {
            if (InventoryService.Instance == null || InventoryService.Instance.Count == 0)
            {
                Debug.LogWarning("[ForgeDebugHarness] Inventory is empty.", this);
                return;
            }

            instanceId = InventoryService.Instance.GetAllItems()[0].InstanceId;
            Debug.Log($"[ForgeDebugHarness] Selected {instanceId}.", this);
        }

        [ContextMenu("Forge Debug/Upgrade Selected")]
        private void UpgradeSelected()
        {
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Upgrade(instanceId)
                : ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.ServiceUnavailable, instanceId, "ForgeSystem missing.");
            Debug.Log($"[ForgeDebugHarness] Upgrade success={result.Success}: {result.Message}", this);
        }

        [ContextMenu("Forge Debug/Salvage Selected")]
        private void SalvageSelected()
        {
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Salvage(instanceId)
                : ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.ServiceUnavailable, instanceId, "ForgeSystem missing.");
            Debug.Log($"[ForgeDebugHarness] Salvage success={result.Success}: {result.Message}", this);
        }
    }
}
