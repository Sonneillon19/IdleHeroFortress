using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Recommendations;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    public sealed class EquipmentInventoryEntryUI : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Image rarityFrameImage;
        [SerializeField] private Image selectionHighlightImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text slotAndRarityText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text ownershipText;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private TMP_Text lockActionText;
        [SerializeField] private TMP_Text detailsActionText;
        [SerializeField] private GameObject equippedIndicator;
        [SerializeField] private GameObject lockedIndicator;

        [Header("Upgrade Recommendation (Optional)")]
        [SerializeField] private GameObject upgradeIndicator;
        [SerializeField] private TMP_Text upgradeText;
        [SerializeField] private GameObject bestRecommendationIndicator;

        [Header("Actions")]
        [SerializeField] private Button actionButton;
        [SerializeField] private Button lockButton;
        [SerializeField] private Button detailsButton;

        private EquipmentInstanceData item;
        private Action<string> onEquipRequested;
        private Action<string, bool> onLockRequested;
        private Action<string> onSelectionRequested;

        public string InstanceId => item?.InstanceId;

        private void Awake()
        {
            if (actionButton != null) actionButton.onClick.AddListener(HandleActionClicked);
            if (lockButton != null) lockButton.onClick.AddListener(HandleLockClicked);
            if (detailsButton != null) detailsButton.onClick.AddListener(HandleDetailsClicked);
        }

        private void OnDestroy()
        {
            if (actionButton != null) actionButton.onClick.RemoveListener(HandleActionClicked);
            if (lockButton != null) lockButton.onClick.RemoveListener(HandleLockClicked);
            if (detailsButton != null) detailsButton.onClick.RemoveListener(HandleDetailsClicked);
        }

        public void Bind(
            EquipmentInstanceData instance,
            EquipmentDefinition definition,
            bool isEquippedBySelectedHero,
            string ownerHeroId,
            bool isSelected,
            EquipmentUpgradeEvaluation evaluation,
            Action<string> equipCallback,
            Action<string, bool> lockCallback,
            Action<string> selectionCallback)
        {
            item = instance;
            onEquipRequested = equipCallback;
            onLockRequested = lockCallback;
            onSelectionRequested = selectionCallback;

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            Color rarityColor = RarityPalette.Accent(instance != null ? instance.Rarity : EquipmentRarity.Common);
            if (rarityFrameImage != null) rarityFrameImage.color = rarityColor;
            if (selectionHighlightImage != null)
            {
                selectionHighlightImage.color = rarityColor;
                selectionHighlightImage.gameObject.SetActive(isSelected);
            }

            if (nameText != null)
            {
                nameText.text = EquipmentUIFormatter.FormatItemName(definition, instance);
                nameText.color = RarityPalette.Text(instance?.Rarity ?? EquipmentRarity.Common);
            }

            if (slotAndRarityText != null) slotAndRarityText.text = EquipmentUIFormatter.FormatClassification(definition, instance);
            if (statsText != null) statsText.text = EquipmentUIFormatter.FormatStats(definition, instance);

            if (ownershipText != null)
            {
                ownershipText.text = EquipmentUIFormatter.FormatOwnership(ownerHeroId, isEquippedBySelectedHero);
                ownershipText.gameObject.SetActive(!string.IsNullOrWhiteSpace(ownershipText.text));
            }

            if (equippedIndicator != null) equippedIndicator.SetActive(isEquippedBySelectedHero);

            bool isLocked = instance != null && instance.IsLocked;
            if (lockedIndicator != null) lockedIndicator.SetActive(isLocked);

            RefreshRecommendation(evaluation);

            if (actionText != null)
                actionText.text = isEquippedBySelectedHero ? "Equipped" : !string.IsNullOrWhiteSpace(ownerHeroId) ? "Transfer" : "Equip";
            if (actionButton != null)
            {
                actionButton.interactable = instance != null && !isEquippedBySelectedHero;
                actionButton.gameObject.SetActive(true);
            }

            if (lockActionText != null) lockActionText.text = isLocked ? "Unlock" : "Lock";
            if (lockButton != null) lockButton.interactable = instance != null;
            if (detailsActionText != null) detailsActionText.text = isSelected ? "Selected" : "Details";
            if (detailsButton != null) detailsButton.interactable = instance != null && !isSelected;
        }

        private void RefreshRecommendation(EquipmentUpgradeEvaluation evaluation)
        {
            bool showUpgrade = evaluation.IsUpgrade;
            if (upgradeIndicator != null) upgradeIndicator.SetActive(showUpgrade);
            if (bestRecommendationIndicator != null) bestRecommendationIndicator.SetActive(evaluation.IsBestRecommendation);

            if (upgradeText != null)
            {
                upgradeText.gameObject.SetActive(showUpgrade || evaluation.IsEquippedBySelectedHero);
                upgradeText.text = evaluation.IsEquippedBySelectedHero
                    ? "EQUIPPED"
                    : evaluation.IsBestRecommendation
                        ? $"BEST  +{evaluation.ScoreDifference}"
                        : showUpgrade ? $"UPGRADE  +{evaluation.ScoreDifference}" : string.Empty;
            }
        }

        private void HandleActionClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId)) return;
            onEquipRequested?.Invoke(item.InstanceId);
        }

        private void HandleLockClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId)) return;
            onLockRequested?.Invoke(item.InstanceId, !item.IsLocked);
        }

        private void HandleDetailsClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId)) return;
            onSelectionRequested?.Invoke(item.InstanceId);
        }
    }
}
