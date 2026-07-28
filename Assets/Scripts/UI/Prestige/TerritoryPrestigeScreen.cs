using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Prestige
{
    public sealed class TerritoryPrestigeScreen : UIScreen
    {
        [Header("Summary")]
        [SerializeField] private TMP_Text territoryNameText;
        [SerializeField] private TMP_Text currentWaveText;
        [SerializeField] private TMP_Text cycleBestWaveText;
        [SerializeField] private TMP_Text historicalBestWaveText;
        [SerializeField] private TMP_Text prestigeCountText;
        [SerializeField] private TMP_Text currencyBalanceText;

        [Header("Reward")]
        [SerializeField] private Image currencyIcon;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text nextRewardHintText;

        [Header("Reset Information")]
        [SerializeField] private TMP_Text willResetText;
        [SerializeField] private TMP_Text willKeepText;

        [Header("Actions")]
        [SerializeField] private Button prestigeButton;
        [SerializeField] private Button backButton;

        [Header("Confirmation")]
        [SerializeField] private GameObject confirmationPanel;
        [SerializeField] private TMP_Text confirmationText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text feedbackText;

        protected override void OnInitialize()
        {
            if (prestigeButton != null) prestigeButton.onClick.AddListener(OpenConfirmation);
            if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmPrestige);
            if (cancelButton != null) cancelButton.onClick.AddListener(CloseConfirmation);
            if (backButton != null) backButton.onClick.AddListener(HandleBack);

            EventBus.Subscribe<TerritoryProgressChangedEvent>(HandleProgressChanged);
            EventBus.Subscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
            EventBus.Subscribe<TerritoryPrestigeCompletedEvent>(HandlePrestigeCompleted);
        }

        protected override void OnOpen()
        {
            CloseConfirmation();
            if (feedbackText != null) feedbackText.text = string.Empty;
        }

        protected override void OnRefresh()
        {
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            TerritoryPrestigePreview preview = system != null ? system.GetActivePreview() : default;

            if (territoryNameText != null) territoryNameText.text = string.IsNullOrWhiteSpace(preview.TerritoryName) ? "Territory Prestige" : preview.TerritoryName;
            if (currentWaveText != null) currentWaveText.text = $"Current Wave: {preview.CurrentWave:N0}";
            if (cycleBestWaveText != null) cycleBestWaveText.text = $"Cycle Best: {preview.CycleBestWave:N0}";
            if (historicalBestWaveText != null) historicalBestWaveText.text = $"Historical Best: {preview.HistoricalBestWave:N0}";
            if (prestigeCountText != null) prestigeCountText.text = $"Prestiges: {preview.PrestigeCount:N0}";
            if (currencyBalanceText != null) currencyBalanceText.text = $"{preview.CurrencyName}: {preview.CurrentCurrency:N0}";
            if (rewardText != null) rewardText.text = preview.CanPrestige ? $"Reward: +{preview.Reward:N0} {preview.CurrencyName}" : "Prestige unavailable";
            if (nextRewardHintText != null) nextRewardHintText.text = preview.CanPrestige ? $"Next reward increase at wave {preview.NextRewardWave:N0}" : $"Reach the required cycle wave to Prestige.";
            if (prestigeButton != null) prestigeButton.interactable = preview.CanPrestige && system != null && !system.IsProcessing;

            TerritoryPrestigeSettings settings = system?.Settings;
            if (currencyIcon != null)
            {
                currencyIcon.sprite = settings != null ? settings.DefaultCurrencyIcon : null;
                currencyIcon.enabled = currencyIcon.sprite != null;
            }

            if (willResetText != null)
                willResetText.text = "WILL RESET\n• Current territory wave\n• Boss farming and retry state\n• Configured normal resources";
            if (willKeepText != null)
                willKeepText.text = "WILL KEEP\n• Historical wave record\n• Heroes and hero levels\n• Army and equipment\n• Forge progress\n• Gems\n• Other territories\n• Territory Prestige currency";
        }

        private void OpenConfirmation()
        {
            TerritoryPrestigePreview preview = TerritoryPrestigeSystem.Instance != null
                ? TerritoryPrestigeSystem.Instance.GetActivePreview()
                : default;

            if (!preview.CanPrestige)
                return;

            if (confirmationText != null)
                confirmationText.text = $"Reset {preview.TerritoryName} to wave 1 and receive {preview.Reward:N0} {preview.CurrencyName}?";
            if (confirmationPanel != null) confirmationPanel.SetActive(true);
        }

        private void CloseConfirmation()
        {
            if (confirmationPanel != null) confirmationPanel.SetActive(false);
        }

        private void ConfirmPrestige()
        {
            CloseConfirmation();
            TerritoryPrestigeResult result = TerritoryPrestigeSystem.Instance != null
                ? TerritoryPrestigeSystem.Instance.PrestigeActiveTerritory()
                : TerritoryPrestigeResult.Failed(TerritoryPrestigeFailureReason.ServiceUnavailable, string.Empty, "TerritoryPrestigeSystem is missing.");

            if (feedbackText != null)
                feedbackText.text = result.Message;
            Refresh();
        }

        private void HandlePrestigeCompleted(TerritoryPrestigeCompletedEvent eventData)
        {
            if (feedbackText != null)
                feedbackText.text = eventData.Result.Message;
            Refresh();
        }

        private void HandleProgressChanged(TerritoryProgressChangedEvent _) => Refresh();
        private void HandleTerritoryChanged(TerritoryChangedEvent _) => Refresh();

        private void HandleBack()
        {
            if (ScreenManager.Instance == null || !ScreenManager.Instance.Back())
                ScreenManager.Instance?.CloseCurrentScreen();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(HandleProgressChanged);
            EventBus.Unsubscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
            EventBus.Unsubscribe<TerritoryPrestigeCompletedEvent>(HandlePrestigeCompleted);
        }
    }
}
