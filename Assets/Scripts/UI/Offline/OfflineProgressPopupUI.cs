using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Offline;
using IdleHeroFortress.UI.Formatting;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Offline
{
    /// <summary>
    /// Displays a readable report of resources generated while the player was away.
    /// Rewards remain pending until the player presses Claim.
    /// This keeps the flow ready for future optional rewarded-ad multipliers.
    /// </summary>
    public sealed class OfflineProgressPopupUI : UIScreen
    {
        [Header("Popup Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text timeAwayText;
        [SerializeField] private TMP_Text totalRewardText;
        [SerializeField] private TMP_Text capNoticeText;

        [Header("Entries")]
        [SerializeField] private Transform rewardsContainer;
        [SerializeField] private OfflineRewardEntryUI rewardEntryPrefab;

        [Header("Actions")]
        [SerializeField] private Button claimButton;

        [Header("Behavior")]
        [SerializeField] private bool openAutomatically = true;
        [SerializeField] private string fallbackTitle = "Welcome Back!";

        private readonly List<OfflineRewardEntryUI> spawnedEntries = new();
        private OfflineProgressCalculatedEvent pendingEvent;
        private bool hasPendingEvent;

        protected override void OnInitialize()
        {
            if (claimButton != null)
                claimButton.onClick.AddListener(HandleClaimClicked);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<OfflineProgressCalculatedEvent>(HandleOfflineProgressCalculated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<OfflineProgressCalculatedEvent>(HandleOfflineProgressCalculated);
        }

        protected override void OnOpen()
        {
            PullPendingReportFromSystemIfNeeded();
        }

        protected override void OnRefresh()
        {
            PullPendingReportFromSystemIfNeeded();

            if (!hasPendingEvent)
                return;

            Render(pendingEvent);
        }

        private void HandleOfflineProgressCalculated(OfflineProgressCalculatedEvent evt)
        {
            pendingEvent = evt;
            hasPendingEvent = true;

            if (openAutomatically && ScreenManager.Instance != null)
                ScreenManager.Instance.OpenScreen(ScreenId);
            else
                Render(evt);
        }

        private void PullPendingReportFromSystemIfNeeded()
        {
            if (hasPendingEvent)
                return;

            if (OfflineProgressSystem.Instance == null || !OfflineProgressSystem.Instance.HasPendingOfflineReport)
                return;

            pendingEvent = new OfflineProgressCalculatedEvent(
                OfflineProgressSystem.Instance.LastOfflineReport,
                OfflineProgressSystem.Instance.LastActualOfflineSeconds,
                OfflineProgressSystem.Instance.LastRewardedOfflineSeconds,
                OfflineProgressSystem.Instance.LastWasCapped
            );

            hasPendingEvent = true;
        }

        private void Render(OfflineProgressCalculatedEvent evt)
        {
            ProductionReport report = evt.Report;

            if (titleText != null)
                titleText.text = fallbackTitle;

            if (timeAwayText != null)
            {
                string actual = FormatDuration(evt.ActualOfflineSeconds);
                string rewarded = FormatDuration(evt.RewardedOfflineSeconds);
                timeAwayText.text = evt.WasCapped
                    ? $"Tiempo fuera: {actual} · Tiempo recompensado: {rewarded}"
                    : $"Tiempo fuera: {actual}";
            }

            int totalGold = report != null
                ? report.GetTotalForResource(ResourceType.Gold)
                : 0;

            if (totalRewardText != null)
                totalRewardText.text = $"Total: +{ResourceAmountFormatter.FormatAmount(totalGold)} Oro";

            if (capNoticeText != null)
            {
                var expedition = OfflineProgressSystem.Instance?.PendingProgress;
                bool hasExpedition = expedition != null && expedition.ExpeditionStartWave > 0;
                string summary = hasExpedition
                    ? $"Forgotten Forest · {expedition.WavesCleared} oleadas superadas · {expedition.FarmVictories} de farmeo"
                    : string.Empty;
                if (hasExpedition)
                {
                    summary += expedition.BlockedBossWave > 0
                        ? $"\nOleada {expedition.ExpeditionCurrentWave} · Jefe pendiente en {expedition.BlockedBossWave}"
                        : $"\nSiguiente oleada: {expedition.ExpeditionCurrentWave}";
                }
                if (evt.WasCapped)
                    summary += hasExpedition ? " · Límite offline" : "Alcanzaste el límite de recompensas offline.";

                capNoticeText.gameObject.SetActive(summary.Length > 0);
                capNoticeText.text = summary;
            }

            ClearEntries();

            if (report == null || rewardEntryPrefab == null || rewardsContainer == null)
                return;

            foreach (ProductionReportEntry entry in report.Entries)
            {
                OfflineRewardEntryUI entryUI = Instantiate(rewardEntryPrefab, rewardsContainer);
                entryUI.Bind(entry);
                spawnedEntries.Add(entryUI);
            }
        }

        private void ClearEntries()
        {
            for (int i = spawnedEntries.Count - 1; i >= 0; i--)
            {
                if (spawnedEntries[i] != null)
                    Destroy(spawnedEntries[i].gameObject);
            }

            spawnedEntries.Clear();
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(HandleClaimClicked);
        }

        private void HandleClaimClicked()
        {
            ProductionReport claimedReport = hasPendingEvent ? pendingEvent.Report : null;

            if (OfflineProgressSystem.Instance == null || !OfflineProgressSystem.Instance.ClaimPendingOfflineRewards())
                return;

            if (claimedReport != null)
                EventBus.Publish(new OfflineRewardClaimedEvent(claimedReport));

            hasPendingEvent = false;

            if (ScreenManager.Instance == null)
            {
                Close();
                return;
            }

            if (!ScreenManager.Instance.Back())
                ScreenManager.Instance.CloseCurrentScreen();
        }

        private static string FormatDuration(float seconds)
        {
            TimeSpan duration = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));

            if (duration.TotalHours >= 1d)
                return $"{(int)duration.TotalHours}h {duration.Minutes}m";

            if (duration.TotalMinutes >= 1d)
                return $"{duration.Minutes}m {duration.Seconds}s";

            return $"{duration.Seconds}s";
        }
    }
}
