using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.UI.Framework;
using IdleHeroFortress.UI.Formatting;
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

            TerritoryPrestigeSettings settings = system?.Settings;
            if (territoryNameText != null) territoryNameText.text = $"Renacer · {preview.TerritoryName}";
            if (currentWaveText != null) currentWaveText.text = $"Oleada actual: {preview.CurrentWave:N0}";
            if (cycleBestWaveText != null) cycleBestWaveText.text = $"Récord del ciclo: {preview.CycleBestWave:N0}";
            if (historicalBestWaveText != null) historicalBestWaveText.text = $"Récord histórico: {preview.HistoricalBestWave:N0}";
            if (prestigeCountText != null) prestigeCountText.text = $"Renacimientos: {preview.PrestigeCount:N0}";
            if (currencyBalanceText != null) currencyBalanceText.text = $"{preview.CurrencyName}: {ResourceAmountFormatter.FormatAmount(preview.CurrentCurrency)}";
            if (rewardText != null) rewardText.text = preview.CanPrestige
                ? $"+{ResourceAmountFormatter.FormatAmount(preview.Reward)} {preview.CurrencyName} · {ResourceAmountFormatter.FormatAmount(preview.GoldRefund)} oro"
                : "Renacer bloqueado";
            if (nextRewardHintText != null) nextRewardHintText.text = preview.CanPrestige
                ? $"La recompensa aumenta en la oleada {preview.NextRewardWave:N0}."
                : settings != null ? $"Alcanza la oleada {settings.SafeMinimumCycleWave:N0} en este ciclo." : string.Empty;
            if (prestigeButton != null) prestigeButton.interactable = preview.CanPrestige && system != null && !system.IsProcessing;

            if (currencyIcon != null)
            {
                currencyIcon.sprite = settings != null ? settings.DefaultCurrencyIcon : null;
                currencyIcon.enabled = currencyIcon.sprite != null;
            }

            if (willResetText != null)
                willResetText.text = "<b>Vuelves al nivel 1</b>\nOleada, héroes y mineros.\nTu saldo se sustituye por el 25 %\nde lo invertido en Héroes y Mina.\nConservas equipo y desbloqueos.";
            if (willKeepText != null)
                willKeepText.text = "<b>Por cada Renacer</b>\nHéroes: +25 % daño, vida y cura\nMina: +20 % de producción\nEnemigos: +10 % vida y daño\nPrimer Renacer: −20 % vida de jefes";
        }

        private void OpenConfirmation()
        {
            TerritoryPrestigePreview preview = TerritoryPrestigeSystem.Instance != null
                ? TerritoryPrestigeSystem.Instance.GetActivePreview()
                : default;

            if (!preview.CanPrestige)
                return;

            if (confirmationText != null)
                confirmationText.text = $"¿Renacer por +{ResourceAmountFormatter.FormatAmount(preview.Reward)} {preview.CurrencyName}?\nOleada, héroes y mineros vuelven a 1.\nTu nuevo saldo será de {ResourceAmountFormatter.FormatAmount(preview.GoldRefund)} oro.";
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
