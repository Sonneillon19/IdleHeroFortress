using System;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Save;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Producers
{
    /// <summary>
    /// Reusable UI card for any ProducerDefinition.
    ///
    /// This card does not own gameplay state. It reads ProducerSystem data and delegates
    /// upgrade/unlock actions through callbacks provided by the parent screen.
    /// </summary>
    public sealed class ProducerCardUI : MonoBehaviour
    {
        [Header("Main UI")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text tierText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text productionText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image costIcon;

        [Header("Buttons")]
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button unlockButton;
        [SerializeField] private TMP_Text upgradeButtonText;
        [SerializeField] private TMP_Text unlockButtonText;

        [Header("Optional State Roots")]
        [SerializeField] private GameObject unlockedRoot;
        [SerializeField] private GameObject lockedRoot;
        [SerializeField] private GameObject maxLevelRoot;

        [Header("Labels")]
        [SerializeField] private string upgradeLabel = "Upgrade";
        [SerializeField] private string unlockLabel = "Unlock";
        [SerializeField] private string lockedLabel = "Locked";
        [SerializeField] private string maxLevelLabel = "MAX";

        private ProducerDefinition definition;
        internal Button UpgradeButton => upgradeButton;
        internal string ProducerId => definition?.ProducerId;
        private int lastLevel;
        private int lastQuantity;
        private int lastRequestedQuantity;
        private long batchCost;
        private Action<ProducerDefinition> onUpgradeClicked;
        private Action<ProducerDefinition> onUnlockClicked;

        private void Awake()
        {
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(HandleUpgradeClicked);

            if (unlockButton != null)
                unlockButton.onClick.AddListener(HandleUnlockClicked);
        }

        private void OnDestroy()
        {
            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);

            if (unlockButton != null)
                unlockButton.onClick.RemoveListener(HandleUnlockClicked);
        }

        public void Initialize(
            ProducerDefinition producerDefinition,
            Action<ProducerDefinition> upgradeClickedCallback,
            Action<ProducerDefinition> unlockClickedCallback
        )
        {
            definition = producerDefinition;
            lastLevel = 0;
            onUpgradeClicked = upgradeClickedCallback;
            onUnlockClicked = unlockClickedCallback;

            Refresh();
        }

        public void Refresh()
        {
            if (definition == null)
            {
                SetEmptyState();
                return;
            }

            ProducerSystem producerSystem = ProducerSystem.Instance;
            ProducerProgressData progress = producerSystem != null
                ? producerSystem.GetProgress(definition.ProducerId)
                : null;

            bool isUnlocked = progress != null && progress.IsUnlocked;
            int level = progress != null ? Mathf.Max(1, progress.Level) : 1;
            bool isMaxLevel = ProducerCalculator.IsMaxLevel(definition, level);
            if (lastLevel != level || lastRequestedQuantity != UpgradeBatch.Quantity)
            {
                lastRequestedQuantity = UpgradeBatch.Quantity;
                lastQuantity = ProducerCalculator.GetBatchCount(definition, level, lastRequestedQuantity);
                batchCost = ProducerCalculator.GetBatchCost(definition, level, lastQuantity);
                lastLevel = level;
            }

            if (nameText != null)
                nameText.text = definition.DisplayName;

            if (descriptionText != null)
                descriptionText.text = definition.Description;

            if (tierText != null)
                tierText.text = $"Tier {Mathf.Max(1, definition.Tier)}";

            if (levelText != null)
                levelText.text = isUnlocked ? $"Nv. {level}" : lockedLabel;

            if (iconImage != null)
            {
                Sprite spriteToShow = isUnlocked || definition.LockedIcon == null
                    ? definition.Icon
                    : definition.LockedIcon;

                iconImage.sprite = spriteToShow;
                iconImage.enabled = spriteToShow != null;
            }

            RefreshProduction(isUnlocked, level, isMaxLevel);
            RefreshCosts(isUnlocked, level, isMaxLevel);
            RefreshInteractableState(isUnlocked, isMaxLevel);
            RefreshStateRoots(isUnlocked, isMaxLevel);
        }

        private void RefreshProduction(bool isUnlocked, int level, bool isMaxLevel)
        {
            if (productionText == null)
                return;

            if (!isUnlocked)
            {
                float baseProduction = ProducerCalculator.GetProductionPerSecond(definition, 1);
                productionText.text = $"{ResourceAmountFormatter.FormatRate(baseProduction)} {ResourceLabel(definition.ResourceType)}/s";
                return;
            }

            float currentProduction = ProducerCalculator.GetProductionPerSecond(definition, level);
            string current = ResourceAmountFormatter.FormatRate(currentProduction);
            float nextProduction = isMaxLevel ? currentProduction : ProducerCalculator.GetProductionPerSecond(definition, level + lastQuantity);
            string rate = isMaxLevel ? current : $"{current} > {ResourceAmountFormatter.FormatRate(nextProduction)}";
            productionText.text = $"{rate} {ResourceLabel(definition.ResourceType)}/s";
        }

        private static string ResourceLabel(ResourceType resource) =>
            resource == ResourceType.Gold ? "oro" : resource.ToString();

        private void RefreshCosts(bool isUnlocked, int level, bool isMaxLevel)
        {
            if (costText == null)
                return;

            bool atLimit = isUnlocked && isMaxLevel;
            costText.enabled = !atLimit;
            ResourceType resource = isUnlocked ? definition.UpgradeCostResource : definition.UnlockCostResource;
            bool showCoin = !atLimit && resource == ResourceType.Gold && costIcon != null;
            if (costIcon != null)
                costIcon.enabled = showCoin;
            if (atLimit)
            {
                costText.text = string.Empty;
                return;
            }

            long cost = isUnlocked ? batchCost : definition.UnlockCost;
            string amount = ResourceAmountFormatter.FormatAmount(cost);
            string caption = showCoin ? amount : $"{amount} {ResourceLabel(resource)}";
            if (costText.text == caption)
                return;

            costText.text = caption;
            if (costIcon == null)
                return;

            // Center the coin and the amount together, including long upgrade prices.
            RectTransform price = costText.rectTransform;
            price.anchoredPosition = new Vector2(showCoin ? 23f : -3f, price.anchoredPosition.y);
            if (showCoin)
            {
                float width = Mathf.Min(costText.preferredWidth, price.rect.width);
                float coinX = price.anchoredPosition.x - width * 0.5f - costIcon.rectTransform.rect.width * 0.5f - 10f;
                costIcon.rectTransform.anchoredPosition = new Vector2(coinX, price.anchoredPosition.y);
            }
        }

        private void RefreshInteractableState(bool isUnlocked, bool isMaxLevel)
        {
            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = isMaxLevel ? maxLevelLabel : $"{upgradeLabel} x{lastQuantity}";
                upgradeButtonText.rectTransform.anchoredPosition = new Vector2(0f, isMaxLevel ? 0f : 32f);
            }

            if (unlockButtonText != null)
                unlockButtonText.text = unlockLabel;

            if (upgradeButton != null)
            {
                upgradeButton.gameObject.SetActive(isUnlocked);
                upgradeButton.interactable = isUnlocked && !isMaxLevel && CanAffordUpgrade();
            }

            if (unlockButton != null)
            {
                unlockButton.gameObject.SetActive(!isUnlocked);
                unlockButton.interactable = !isUnlocked && CanAffordUnlock();
            }

            if (statusText != null)
            {
                if (!isUnlocked)
                    statusText.text = lockedLabel;
                else if (isMaxLevel)
                    statusText.text = maxLevelLabel;
                else
                    statusText.text = "Active";
            }
        }

        private void RefreshStateRoots(bool isUnlocked, bool isMaxLevel)
        {
            if (unlockedRoot != null)
                unlockedRoot.SetActive(isUnlocked);

            if (lockedRoot != null)
                lockedRoot.SetActive(!isUnlocked);

            if (maxLevelRoot != null)
                maxLevelRoot.SetActive(isUnlocked && isMaxLevel);
        }

        private bool CanAffordUpgrade()
        {
            if (ResourceSystem.Instance == null || definition == null || ProducerSystem.Instance == null)
                return false;

            return batchCost > 0 && batchCost <= int.MaxValue &&
                ResourceSystem.Instance.CanSpend(definition.UpgradeCostResource, (int)batchCost);
        }

        private bool CanAffordUnlock()
        {
            if (ResourceSystem.Instance == null || definition == null)
                return false;

            if (definition.UnlockCost <= 0)
                return true;

            return ResourceSystem.Instance.CanSpend(definition.UnlockCostResource, definition.UnlockCost);
        }

        private void SetEmptyState()
        {
            if (nameText != null)
                nameText.text = "Producer";

            if (descriptionText != null)
                descriptionText.text = string.Empty;

            if (tierText != null)
                tierText.text = string.Empty;

            if (levelText != null)
                levelText.text = string.Empty;

            if (productionText != null)
                productionText.text = string.Empty;

            if (costText != null)
                costText.text = string.Empty;

            if (costIcon != null)
                costIcon.enabled = false;

            if (statusText != null)
                statusText.text = string.Empty;

            if (iconImage != null)
                iconImage.enabled = false;

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            if (unlockButton != null)
                unlockButton.interactable = false;
        }

        private void HandleUpgradeClicked()
        {
            if (definition == null)
                return;

            onUpgradeClicked?.Invoke(definition);
        }

        private void HandleUnlockClicked()
        {
            if (definition == null)
                return;

            onUnlockClicked?.Invoke(definition);
        }
    }
}
