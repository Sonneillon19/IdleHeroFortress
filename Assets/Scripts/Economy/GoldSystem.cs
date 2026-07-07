using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Economy
{
    /// <summary>
    /// Handles gold rewards from defeated enemies.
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
            {
                transform.SetParent(null);
            }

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

        private void OnApplicationQuit()
        {
            Instance = null;
        }

        public int GetCurrentGold()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return 0;

            return SaveManager.Instance.CurrentSave.Gold;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                return;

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

            int previousGold = SaveManager.Instance.CurrentSave.Gold;
            int newGold = previousGold + amount;

            SaveManager.Instance.CurrentSave.Gold = newGold;

            EventBus.Publish(new GoldChangedEvent(previousGold, newGold));

            Debug.Log($"[GoldSystem] Gold added: {amount} | Total: {newGold}");
        }

        public bool CanSpendGold(int amount)
        {
            return amount > 0 && GetCurrentGold() >= amount;
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0)
                return false;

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

            int previousGold = SaveManager.Instance.CurrentSave.Gold;

            if (previousGold < amount)
            {
                Debug.LogWarning($"[GoldSystem] Not enough gold. Required: {amount}, Available: {previousGold}");
                return false;
            }

            int newGold = previousGold - amount;
            SaveManager.Instance.CurrentSave.Gold = newGold;

            EventBus.Publish(new GoldChangedEvent(previousGold, newGold));

            Debug.Log($"[GoldSystem] Gold spent: {amount} | Total: {newGold}");

            return true;
        }
    }
}