using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge
{
    public sealed class ForgeSystem : MonoBehaviour
    {
        public static ForgeSystem Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private ForgeSettings settings;

        public ForgeSettings Settings => settings;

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
            if (settings == null)
                Debug.LogError("[ForgeSystem] ForgeSettings is not assigned.", this);
        }

        public bool TryGetUpgradeCost(string instanceId, out int goldCost, out int dustCost)
        {
            goldCost = 0;
            dustCost = 0;
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return false;
            if (item.Level >= definition.MaxLevel || settings == null)
                return false;

            goldCost = settings.GetUpgradeGoldCost(item.Level, item.Rarity);
            dustCost = settings.GetUpgradeDustCost(item.Level, item.Rarity);
            return true;
        }

        public ForgeOperationResult Upgrade(string instanceId)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));

            if (settings == null || ResourceSystem.Instance == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.ServiceUnavailable, instanceId, "Forge services are not ready."));

            if (item.Level >= definition.MaxLevel)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.MaximumLevelReached, instanceId, "This item has reached its maximum level."));

            int goldCost = settings.GetUpgradeGoldCost(item.Level, item.Rarity);
            int dustCost = settings.GetUpgradeDustCost(item.Level, item.Rarity);

            if (goldCost > 0 && !ResourceSystem.Instance.CanSpend(ResourceType.Gold, goldCost))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.InsufficientGold, instanceId, "Not enough Gold."));

            if (dustCost > 0 && !ResourceSystem.Instance.CanSpend(ResourceType.ForgeDust, dustCost))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.InsufficientForgeDust, instanceId, "Not enough Forge Dust."));

            if (goldCost > 0 && !ResourceSystem.Instance.TrySpend(ResourceType.Gold, goldCost))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.InsufficientGold, instanceId, "Gold could not be spent."));

            if (dustCost > 0 && !ResourceSystem.Instance.TrySpend(ResourceType.ForgeDust, dustCost))
            {
                if (goldCost > 0)
                    ResourceSystem.Instance.Add(ResourceType.Gold, goldCost);

                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Upgrade,
                    ForgeFailureReason.InsufficientForgeDust, instanceId, "Forge Dust could not be spent."));
            }

            int previousLevel = Mathf.Max(1, item.Level);
            item.Level = Mathf.Min(definition.MaxLevel, previousLevel + 1);
            PersistItemMutation(item.InstanceId, "ForgeUpgrade");

            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Upgrade, item.InstanceId,
                previousLevel, item.Level, goldCost, dustCost, $"Upgraded to level {item.Level}."));
        }

        public ForgeOperationResult Salvage(string instanceId)
        {
            if (!TryGetContext(instanceId, out EquipmentInstanceData item, out _))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage,
                    ForgeFailureReason.InvalidInstance, instanceId, "Equipment item was not found."));

            if (InventoryService.Instance == null || ResourceSystem.Instance == null || settings == null)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage,
                    ForgeFailureReason.ServiceUnavailable, instanceId, "Forge services are not ready."));

            if (InventoryService.Instance.IsEquipped(instanceId))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage,
                    ForgeFailureReason.ItemEquipped, instanceId, "Equipped items cannot be salvaged."));

            if (item.IsLocked)
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage,
                    ForgeFailureReason.ItemLocked, instanceId, "Locked items cannot be salvaged."));

            int dustReward = settings.GetSalvageDust(item.Level, item.Rarity);
            int goldReward = settings.GetSalvageGold(item.Level, item.Rarity);
            int previousLevel = item.Level;

            if (!InventoryService.Instance.Remove(instanceId, "ForgeSalvage"))
                return Publish(ForgeOperationResult.Failed(ForgeOperationType.Salvage,
                    ForgeFailureReason.PersistenceFailed, instanceId, "The item could not be removed."));

            if (dustReward > 0)
                ResourceSystem.Instance.Add(ResourceType.ForgeDust, dustReward);
            if (goldReward > 0)
                ResourceSystem.Instance.Add(ResourceType.Gold, goldReward);

            SaveManager.Instance?.TrySave();
            return Publish(ForgeOperationResult.Succeeded(ForgeOperationType.Salvage, instanceId,
                previousLevel, 0, goldReward, dustReward,
                $"Salvaged for {dustReward} Forge Dust."));
        }

        private bool TryGetContext(string instanceId, out EquipmentInstanceData item, out EquipmentDefinition definition)
        {
            item = null;
            definition = null;

            if (string.IsNullOrWhiteSpace(instanceId) || InventoryService.Instance == null ||
                EquipmentService.Instance == null || EquipmentService.Instance.Database == null)
                return false;

            item = InventoryService.Instance.GetItem(instanceId);
            if (item == null)
                return false;

            definition = EquipmentService.Instance.Database.GetById(item.DefinitionId);
            return definition != null;
        }

        private static void PersistItemMutation(string instanceId, string reason)
        {
            SaveManager.Instance?.TrySave();
            int count = InventoryService.Instance != null ? InventoryService.Instance.Count : 0;
            EventBus.Publish(new InventoryChangedEvent(instanceId, reason, count));
        }

        private static ForgeOperationResult Publish(ForgeOperationResult result)
        {
            EventBus.Publish(new ForgeOperationCompletedEvent(result));
            return result;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
