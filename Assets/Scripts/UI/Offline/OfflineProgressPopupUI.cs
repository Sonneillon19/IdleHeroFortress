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
        private Button bonusButton;
        private TMP_Text bonusLabel;
        private readonly IRewardedVideo video = new SimulatedRewardedVideo();
        private Coroutine playback;

        protected override void OnInitialize()
        {
            if (claimButton == null) return;
            claimButton.onClick.AddListener(HandleClaimClicked);
            bonusButton = Instantiate(claimButton, claimButton.transform.parent);
            bonusButton.name = "SimulatedRewardVideo";
            bonusButton.image.color = new Color32(56, 89, 112, 255);
            bonusLabel = bonusButton.GetComponentInChildren<TMP_Text>();
            bonusLabel.color = new Color32(255, 241, 214, 255);
            bonusLabel.enableAutoSizing = true;
            bonusLabel.fontSizeMin = 23;
            bonusLabel.fontSizeMax = 32;
            bonusLabel.text = "Vídeo simulado x2";
            bonusButton.onClick.AddListener(ToggleVideo);
            SetButtonBounds(claimButton, .035f, .48f);
            SetButtonBounds(bonusButton, .5f, .965f);
        }

        private static void SetButtonBounds(Button button, float left, float right)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(left, 0f);
            rect.anchorMax = new Vector2(right, 0f);
            rect.sizeDelta = new Vector2(0f, 82f);
            rect.anchoredPosition = new Vector2(0f, 64f);
        }

        private void ToggleVideo()
        {
            if (playback != null)
            {
                CancelVideo();
                return;
            }
            if (!hasPendingEvent) return;

            claimButton.interactable = false;
            playback = StartCoroutine(video.Play(
                seconds => bonusLabel.text = $"Cancelar · {seconds} s",
                HandleVideoFinished));
        }

        private void HandleVideoFinished(bool completed)
        {
            playback = null;
            CancelVideo();
            if (completed && hasPendingEvent && IsOpen) Claim(2);
        }

        private void CancelVideo()
        {
            if (playback != null) StopCoroutine(playback);
            playback = null;
            if (bonusLabel != null) bonusLabel.text = "Vídeo simulado x2";
            if (claimButton != null) claimButton.interactable = true;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<OfflineProgressCalculatedEvent>(HandleOfflineProgressCalculated);
        }

        private void OnDisable()
        {
            CancelVideo();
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

            long totalGold = report != null
                ? report.GetTotalForResource(ResourceType.Gold)
                : 0;

            if (totalRewardText != null)
                totalRewardText.text = $"Total: +{ResourceAmountFormatter.FormatAmount(totalGold)} Oro";

            if (capNoticeText != null)
            {
                var expeditions = OfflineProgressSystem.Instance?.PendingProgress?.Expeditions;
                string summary = string.Empty;
                if (expeditions != null)
                {
                    foreach (var expedition in expeditions)
                    {
                        if (summary.Length > 0) summary += "\n";
                        summary += $"{expedition.TerritoryName} · {expedition.WavesCleared} oleadas superadas · {expedition.FarmVictories} de farmeo";
                        summary += expedition.PendingRetryWave > 0
                            ? $"\nFarmeo en {expedition.CurrentWave} · Reintento manual de la oleada {expedition.PendingRetryWave}"
                            : expedition.BlockedBossWave > 0
                            ? $"\nOleada {expedition.CurrentWave} · Jefe pendiente en {expedition.BlockedBossWave}"
                            : $"\nSiguiente oleada: {expedition.CurrentWave}";
                        if (expedition.RecruitedHeroes?.Count > 0)
                            summary += "\n" + expedition.RecruitSummary();
                        if (expedition.FirstVictoryEquipment?.Count > 0)
                            summary += "\n" + expedition.EquipmentSummary();
                    }
                }
                if (evt.WasCapped)
                    summary += summary.Length > 0 ? " · Límite offline" : "Alcanzaste el límite de recompensas offline.";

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

        private void HandleClaimClicked() => Claim(1);

        private void Claim(int multiplier)
        {
            ProductionReport claimedReport = hasPendingEvent ? pendingEvent.Report : null;

            if (OfflineProgressSystem.Instance == null || !OfflineProgressSystem.Instance.ClaimPendingOfflineRewards(multiplier))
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
