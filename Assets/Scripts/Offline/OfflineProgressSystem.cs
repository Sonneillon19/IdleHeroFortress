using System;
using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Managers;
using IdleHeroFortress.UI.Framework;
using UnityEngine;

namespace IdleHeroFortress.Offline
{
    /// <summary>
    /// Calculates offline production when the player returns to the game.
    ///
    /// MVP behavior:
    /// - Stores the last online UTC timestamp in SaveData.
    /// - On startup, calculates elapsed offline time.
    /// - Caps rewarded time to protect balance.
    /// - Previews producer production through the existing Production Pipeline.
    /// - Keeps rewards pending until the player presses Claim.
    /// - Publishes a report for UI/analytics/future missions.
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

        public ProductionReport LastOfflineReport { get; private set; }
        public float LastActualOfflineSeconds { get; private set; }
        public float LastRewardedOfflineSeconds { get; private set; }
        public bool LastWasCapped { get; private set; }
        public bool HasPendingOfflineReport => LastOfflineReport != null && LastOfflineReport.HasProduction;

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
            ProcessStartupOfflineProgress();
        }

        public void ProcessStartupOfflineProgress()
        {
            if (startupProcessed)
                return;

            startupProcessed = true;

            if (!enableOfflineProgress)
            {
                SaveCurrentTimestamp(true);
                return;
            }

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            SaveManager.Instance.CurrentSave.EnsureDefaults();

            long lastTicks = SaveManager.Instance.CurrentSave.LastOnlineUtcTicks;
            long nowTicks = DateTime.UtcNow.Ticks;

            if (lastTicks <= 0L || lastTicks > nowTicks)
            {
                SaveManager.Instance.CurrentSave.LastOnlineUtcTicks = nowTicks;
                SaveManager.Instance?.TrySave();
                return;
            }

            float actualOfflineSeconds = Mathf.Max(0f, (float)new TimeSpan(nowTicks - lastTicks).TotalSeconds);

            if (actualOfflineSeconds < minimumOfflineSeconds)
            {
                SaveManager.Instance.CurrentSave.LastOnlineUtcTicks = nowTicks;
                SaveManager.Instance?.TrySave();
                return;
            }

            float rewardedOfflineSeconds = Mathf.Min(actualOfflineSeconds, maxOfflineSeconds);
            bool wasCapped = actualOfflineSeconds > rewardedOfflineSeconds;

            ProductionReport report = null;

            if (ProducerSystem.Instance != null)
            {
                report = ProducerSystem.Instance.PreviewProduction(
                    rewardedOfflineSeconds,
                    true
                );
            }

            if (report != null && report.HasProduction)
            {
                LastOfflineReport = report;
                LastActualOfflineSeconds = actualOfflineSeconds;
                LastRewardedOfflineSeconds = rewardedOfflineSeconds;
                LastWasCapped = wasCapped;

                EventBus.Publish(new OfflineProgressCalculatedEvent(
                    report,
                    actualOfflineSeconds,
                    rewardedOfflineSeconds,
                    wasCapped
                ));

                if (openPopupAutomatically && ScreenManager.Instance != null)
                    ScreenManager.Instance.OpenScreen(offlinePopupScreenId);
            }
        }

        public bool ClaimPendingOfflineRewards()
        {
            return ClaimPendingOfflineRewards(1);
        }

        public bool ClaimPendingOfflineRewards(int rewardMultiplier)
        {
            if (!HasPendingOfflineReport)
                return false;

            if (ProducerSystem.Instance == null)
            {
                Debug.LogWarning("[OfflineProgressSystem] Cannot claim offline rewards. ProducerSystem is missing.");
                return false;
            }

            ProducerSystem.Instance.ApplyReportResources(
                LastOfflineReport,
                Mathf.Max(1, rewardMultiplier)
            );

            SaveCurrentTimestamp(false);
            ClearPendingOfflineReport();

            if (SaveManager.Instance != null)
                SaveManager.Instance?.TrySave();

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
            if (!pauseStatus || !saveTimestampOnPause)
                return;

            SaveCurrentTimestamp(true);
        }

        private void OnApplicationQuit()
        {
            if (saveTimestampOnQuit)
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
