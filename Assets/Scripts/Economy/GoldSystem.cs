using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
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

        private void OnEnable() => EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        private void OnDisable() => EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            EnemyDefinitionApplier applier = eventData.EnemyObject != null
                ? eventData.EnemyObject.GetComponent<EnemyDefinitionApplier>()
                : null;

            if (applier?.CurrentDefinition?.GrantsScaledGold == false)
            {
                return;
            }

            AddGold(eventData.GoldReward);
        }

        public long GetCurrentGold()
        {
            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.GetAmount(ResourceType.Gold);

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return 0;

            SaveManager.Instance.CurrentSave.EnsureDefaults();
            return SaveManager.Instance.CurrentSave.GetResourceAmount(ResourceType.Gold);
        }

        public void AddGold(long amount)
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

        public bool CanSpendGold(long amount)
        {
            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.CanSpend(ResourceType.Gold, amount);

            return amount > 0 && GetCurrentGold() >= amount;
        }

        public bool TrySpendGold(long amount)
        {
            if (amount <= 0)
                return false;

            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.TrySpend(ResourceType.Gold, amount);

            return TrySpendGoldFallback(amount);
        }

        private void AddGoldFallback(long amount)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogError("[GoldSystem] SaveManager or CurrentSave is null.");
                return;
            }

            SaveManager.Instance.CurrentSave.EnsureDefaults();
            var save = SaveManager.Instance.CurrentSave;
            save.CreditResource(ResourceType.Gold, amount, out long lost);
            save.Balance.Current.LiveLost += lost;
            SaveManager.Instance.TrySave();
        }

        private bool TrySpendGoldFallback(long amount)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return false;

            SaveManager.Instance.CurrentSave.EnsureDefaults();
            long current = SaveManager.Instance.CurrentSave.GetResourceAmount(ResourceType.Gold);

            if (current < amount)
                return false;

            SaveManager.Instance.CurrentSave.SetResourceAmount(ResourceType.Gold, current - amount);
            SaveManager.Instance.TrySave();
            return true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
