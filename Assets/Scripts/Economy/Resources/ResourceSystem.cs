using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Economy.Resources
{
    public sealed class ResourceSystem : MonoBehaviour
    {
        public static ResourceSystem Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (transform.parent != null)
                transform.SetParent(null);

            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            EnsureResourceSaveData();
        }

        public long GetAmount(ResourceType resourceType)
        {
            SaveData saveData = GetOrCreateSaveData();

            if (saveData == null)
                return 0;

            return saveData.GetResourceAmount(resourceType);
        }

        public bool CanSpend(ResourceType resourceType, long amount)
        {
            return amount > 0 && GetAmount(resourceType) >= amount;
        }

        public void Add(ResourceType resourceType, long amount)
        {
            if (amount <= 0)
                return;

            SaveData saveData = GetOrCreateSaveData();

            if (saveData == null)
                return;

            long previousAmount = saveData.GetResourceAmount(resourceType);
            long newAmount = saveData.CreditResource(resourceType, amount, out long lost);
            saveData.Balance.Current.LiveLost += lost;
            if (newAmount == previousAmount) return;

            PublishResourceChanged(resourceType, previousAmount, newAmount);

            Debug.Log($"[ResourceSystem] Added {newAmount - previousAmount} {resourceType}. Total: {newAmount}");
        }

        public bool TrySpend(ResourceType resourceType, long amount)
        {
            if (amount <= 0)
                return false;

            SaveData saveData = GetOrCreateSaveData();

            if (saveData == null)
                return false;

            long previousAmount = saveData.GetResourceAmount(resourceType);

            if (previousAmount < amount)
            {
                Debug.LogWarning($"[ResourceSystem] Not enough {resourceType}. Required: {amount}, Available: {previousAmount}");
                return false;
            }

            long newAmount = previousAmount - amount;
            saveData.SetResourceAmount(resourceType, newAmount);

            PublishResourceChanged(resourceType, previousAmount, newAmount);

            Debug.Log($"[ResourceSystem] Spent {amount} {resourceType}. Total: {newAmount}");

            return true;
        }

        public void SetAmount(ResourceType resourceType, long amount)
        {
            SaveData saveData = GetOrCreateSaveData();

            if (saveData == null)
                return;

            long safeAmount = SaveData.ClampResourceAmount(resourceType, amount);
            long previousAmount = saveData.GetResourceAmount(resourceType);

            if (previousAmount == safeAmount)
                return;

            saveData.SetResourceAmount(resourceType, safeAmount);
            PublishResourceChanged(resourceType, previousAmount, safeAmount);
        }

        public void EnsureResourceSaveData()
        {
            SaveData saveData = GetOrCreateSaveData();

            if (saveData == null)
                return;

            saveData.EnsureDefaults();
            SaveManager.Instance.Save();
        }

        private SaveData GetOrCreateSaveData()
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[ResourceSystem] SaveManager.Instance is null.");
                return null;
            }

            if (SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogWarning("[ResourceSystem] CurrentSave is null. Creating new save.");
                SaveManager.Instance.CreateNewSave();
            }

            SaveManager.Instance.CurrentSave.EnsureDefaults();
            return SaveManager.Instance.CurrentSave;
        }

        internal void PublishResourceChanged(ResourceType resourceType, long previousAmount, long newAmount)
        {
            EventBus.Publish(new ResourceChangedEvent(resourceType, previousAmount, newAmount));

            if (resourceType == ResourceType.Gold)
                EventBus.Publish(new GoldChangedEvent(previousAmount, newAmount));
        }

        private void OnApplicationQuit()
        {
            SaveManager.Instance?.TrySave(logSuccess: false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
