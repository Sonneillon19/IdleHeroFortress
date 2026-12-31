using System;
using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Framework;
using UnityEngine;

namespace IdleHeroFortress.Offline
{
    /// <summary>
    /// Resolves offline production and expedition progress at startup, then persists
    /// the consumed time and pending rewards together.
    /// </summary>
    public sealed class OfflineProgressSystem : MonoBehaviour
    {
        public static OfflineProgressSystem Instance { get; private set; }

        [Header("Offline Progress")]
        [SerializeField] private bool enableOfflineProgress = true;
        [SerializeField] private float minimumOfflineSeconds = 60f;
        [SerializeField] private float maxOfflineSeconds = 7200f;

        [Header("Save")]
        [SerializeField] private bool saveTimestampOnPause = true;
        [SerializeField] private bool saveTimestampOnQuit = true;

        [Header("UI")]
        [SerializeField] private bool openPopupAutomatically = true;
        [SerializeField] private string offlinePopupScreenId = "offline_progress";

        private bool startupProcessed;
        private bool paused;

        public ProductionReport LastOfflineReport { get; private set; }
        public float LastActualOfflineSeconds { get; private set; }
        public float LastRewardedOfflineSeconds { get; private set; }
        public bool LastWasCapped { get; private set; }
        public OfflineProgressData PendingProgress => SaveManager.Instance?.CurrentSave?.PendingOfflineProgress;
        public bool HasPendingOfflineReport => PendingProgress?.HasContent == true;

        public float MinimumOfflineSeconds => minimumOfflineSeconds;
        public float MaxOfflineSeconds => maxOfflineSeconds;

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

        private IEnumerator Start()
        {
            // Wait one frame so SaveManager, ResourceSystem and ProducerSystem finish their own Start/Awake setup.
            yield return null;
            while (TerritoryManager.Instance != null && !TerritoryManager.Instance.IsReady)
                yield return null;
            ProcessStartupOfflineProgress();
        }

        public void ProcessStartupOfflineProgress()
        {
            if (startupProcessed)
                return;

            SaveManager saveManager = SaveManager.Instance;
            SaveData save = saveManager?.CurrentSave;
            if (save == null)
                return;

            startupProcessed = true;
            if (!enableOfflineProgress)
            {
                SaveCurrentTimestamp(true);
                return;
            }

            save.EnsureDefaults();
            long lastTicks = save.LastOnlineUtcTicks;
            long nowTicks = DateTime.UtcNow.Ticks;
            float actualSeconds = lastTicks > 0L && lastTicks <= nowTicks
                ? (float)TimeSpan.FromTicks(nowTicks - lastTicks).TotalSeconds
                : 0f;
            var pending = save.PendingOfflineProgress ?? new OfflineProgressData();
            int previousInventoryCount = save.Equipment.Inventory.Count;
            bool expeditionChanged = false;

            if (actualSeconds > 0f && actualSeconds >= minimumOfflineSeconds)
            {
                float rewardedSeconds = Mathf.Min(actualSeconds, Mathf.Max(0f, maxOfflineSeconds));
                ProductionReport production = ProducerSystem.Instance?.PreviewProduction(rewardedSeconds, true);
                if (production != null)
                {
                    foreach (ProductionReportEntry entry in production.Entries)
                        pending.AddReward(entry);
                }

                TerritoryManager territoryManager = TerritoryManager.Instance;
                expeditionChanged = new OfflineExpeditionSimulator().Simulate(save, territoryManager?.ActiveTerritory,
                    territoryManager?.ActiveProgress,
                    FindAnyObjectByType<HeroSpawner>(), FindAnyObjectByType<EnemySpawner>(), rewardedSeconds, pending);

                pending.ActualSeconds += actualSeconds;
                pending.RewardedSeconds += rewardedSeconds;
                pending.WasCapped |= actualSeconds > rewardedSeconds;
            }

            save.LastOnlineUtcTicks = nowTicks;
            save.PendingOfflineProgress = pending.HasContent ? pending : null;
            if (expeditionChanged)
            {
                TerritoryManager.Instance.PersistActiveProgress(false);
                if (pending.Expeditions.Exists(e => e.RecruitedHeroes?.Count > 0))
                    Army.ArmyManager.Instance?.RefreshFromSave("StoryRecruit");
            }
            saveManager.TrySave();
            for (int i = previousInventoryCount; i < save.Equipment.Inventory.Count; i++)
                EventBus.Publish(new InventoryChangedEvent(save.Equipment.Inventory[i].InstanceId, "OfflineExpedition", save.Equipment.Inventory.Count));
            if (pending.HasContent)
                PresentPendingProgress(pending);
        }

        private void PresentPendingProgress(OfflineProgressData pending)
        {
            LastOfflineReport = new ProductionReport(pending.RewardedSeconds);
            foreach (ProductionReportEntry entry in pending.Rewards)
                LastOfflineReport.AddEntry(entry);

            LastActualOfflineSeconds = pending.ActualSeconds;
            LastRewardedOfflineSeconds = pending.RewardedSeconds;
            LastWasCapped = pending.WasCapped;
            EventBus.Publish(new OfflineProgressCalculatedEvent(LastOfflineReport,
                LastActualOfflineSeconds, LastRewardedOfflineSeconds, LastWasCapped));

            if (openPopupAutomatically)
                ScreenManager.Instance?.OpenScreen(offlinePopupScreenId);
        }

        public bool ClaimPendingOfflineRewards()
        {
            return ClaimPendingOfflineRewards(1);
        }

        public bool ClaimPendingOfflineRewards(int rewardMultiplier)
        {
            SaveManager saveManager = SaveManager.Instance;
            SaveData save = saveManager?.CurrentSave;
            OfflineProgressData pending = save?.PendingOfflineProgress;
            ResourceSystem resources = ResourceSystem.Instance;
            if (pending?.HasContent != true || resources == null)
                return false;

            var balances = new Dictionary<ResourceType, (long Previous, long Updated)>();
            long previousLifetimeLost = save.Balance.LifetimeLost;
            long previousOfflineLost = save.Balance.Current.OfflineLost;
            foreach (ProductionReportEntry entry in pending.Rewards)
            {
                ResourceType type = entry.ResourceType;
                if (!balances.TryGetValue(type, out var balance))
                    balance = (save.GetResourceAmount(type), save.GetResourceAmount(type));

                int multiplier = Mathf.Max(1, rewardMultiplier);
                long amount = entry.GrossAmount > long.MaxValue / multiplier ? long.MaxValue : entry.GrossAmount * multiplier;
                long updated = save.CreditResource(type, amount, out long lost);
                save.Balance.Current.OfflineLost += lost;
                balances[type] = (balance.Previous, updated);
            }

            save.PendingOfflineProgress = null;
            if (!saveManager.TrySave())
            {
                save.PendingOfflineProgress = pending;
                save.Balance.LifetimeLost = previousLifetimeLost;
                save.Balance.Current.OfflineLost = previousOfflineLost;
                foreach (var balance in balances)
                    save.SetResourceAmount(balance.Key, balance.Value.Previous);
                return false;
            }

            foreach (var balance in balances)
                resources.PublishResourceChanged(balance.Key, balance.Value.Previous, balance.Value.Updated);
            ClearPendingOfflineReport();
            return true;
        }

        public void ClearPendingOfflineReport()
        {
            LastOfflineReport = null;
            LastActualOfflineSeconds = 0f;
            LastRewardedOfflineSeconds = 0f;
            LastWasCapped = false;
        }

        public void SaveCurrentTimestamp(bool writeToDisk)
        {
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager == null || saveManager.CurrentSave == null)
                return;

            saveManager.CurrentSave.LastOnlineUtcTicks = DateTime.UtcNow.Ticks;

            if (writeToDisk)
                saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            paused = pauseStatus;
            if (!pauseStatus || !saveTimestampOnPause)
                return;

            SaveCurrentTimestamp(true);
        }

        private void OnApplicationQuit()
        {
            if (saveTimestampOnQuit && (!paused || !saveTimestampOnPause))
                SaveCurrentTimestamp(false);

            SaveManager.Instance?.TrySave(logSuccess: false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
