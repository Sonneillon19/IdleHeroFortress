using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Economy
{
    /// <summary>
    /// Compatibility facade for systems that still work specifically with Gold.
    /// New economy code should prefer ResourceSystem directly.
    /// </summary>
    public sealed class GoldSystem : MonoBehaviour
    {
        public static GoldSystem Instance { get; private set; }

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

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            AddGold(eventData.GoldReward);
        }

        public int GetCurrentGold()
        {
            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.GetAmount(ResourceType.Gold);

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return 0;

            SaveManager.Instance.CurrentSave.EnsureDefaults();
            return SaveManager.Instance.CurrentSave.GetResourceAmount(ResourceType.Gold);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                return;

            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.Add(ResourceType.Gold, amount);
                return;
            }

            AddGoldFallback(amount);
        }

        public bool CanSpendGold(int amount)
        {
            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.CanSpend(ResourceType.Gold, amount);

            return amount > 0 && GetCurrentGold() >= amount;
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0)
                return false;

            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.TrySpend(ResourceType.Gold, amount);

            return TrySpendGoldFallback(amount);
        }

        private void AddGoldFallback(int amount)
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[GoldSystem] SaveManager.Instance is null.");
                return;
            }

            if (SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogWarning("[GoldSystem] CurrentSave is null. Creating new save.");
                SaveManager.Instance.CreateNewSave();
            }

            SaveManager.Instance.CurrentSave.EnsureDefaults();

            int previousGold = SaveManager.Instance.CurrentSave.GetResourceAmount(ResourceType.Gold);
            int newGold = previousGold + amount;

            SaveManager.Instance.CurrentSave.SetResourceAmount(ResourceType.Gold, newGold);

            EventBus.Publish(new ResourceChangedEvent(ResourceType.Gold, previousGold, newGold));
            EventBus.Publish(new GoldChangedEvent(previousGold, newGold));

            Debug.Log($"[GoldSystem] Gold added: {amount} | Total: {newGold}");
        }

        private bool TrySpendGoldFallback(int amount)
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("[GoldSystem] SaveManager.Instance is null.");
                return false;
            }

            if (SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogWarning("[GoldSystem] CurrentSave is null. Creating new save.");
                SaveManager.Instance.CreateNewSave();
            }

            SaveManager.Instance.CurrentSave.EnsureDefaults();

            int previousGold = SaveManager.Instance.CurrentSave.GetResourceAmount(ResourceType.Gold);

            if (previousGold < amount)
            {
                Debug.LogWarning($"[GoldSystem] Not enough gold. Required: {amount}, Available: {previousGold}");
                return false;
            }

            int newGold = previousGold - amount;
            SaveManager.Instance.CurrentSave.SetResourceAmount(ResourceType.Gold, newGold);

            EventBus.Publish(new ResourceChangedEvent(ResourceType.Gold, previousGold, newGold));
            EventBus.Publish(new GoldChangedEvent(previousGold, newGold));

            Debug.Log($"[GoldSystem] Gold spent: {amount} | Total: {newGold}");

            return true;
        }

        private void OnApplicationQuit()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
