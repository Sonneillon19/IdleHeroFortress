using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    public sealed class EquipmentDetailsPanelUI : MonoBehaviour
    {
        [Header("Selected Item")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Image rarityFrameImage;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text classificationText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text selectedStatsText;
        [SerializeField] private TMP_Text ownershipText;

        [Header("Comparison")]
        [SerializeField] private GameObject comparisonSection;
        [SerializeField] private TMP_Text equippedItemNameText;
        [SerializeField] private TMP_Text equippedStatsText;
        [SerializeField] private TMP_Text differenceText;

        [Header("Actions")]
        [SerializeField] private TMP_Text equipActionText;
        [SerializeField] private TMP_Text lockActionText;
        [SerializeField] private Button equipButton;
        [SerializeField] private Button lockButton;
        [SerializeField] private Button closeButton;

        [Header("Empty State")]
        [SerializeField] private GameObject detailsContent;
        [SerializeField] private GameObject emptyState;

        private EquipmentInstanceData selectedItem;
        private Action<string> onEquipRequested;
        private Action<string, bool> onLockRequested;
        private Action onCloseRequested;

        private void Awake()
        {
            if (equipButton != null)
                equipButton.onClick.AddListener(HandleEquipClicked);
            if (lockButton != null)
                lockButton.onClick.AddListener(HandleLockClicked);
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDestroy()
        {
            if (equipButton != null)
                equipButton.onClick.RemoveListener(HandleEquipClicked);
            if (lockButton != null)
                lockButton.onClick.RemoveListener(HandleLockClicked);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        public void ShowEmpty(Action closeCallback = null)
        {
            selectedItem = null;
            onEquipRequested = null;
            onLockRequested = null;
            onCloseRequested = closeCallback;

            if (detailsContent != null)
                detailsContent.SetActive(false);
            if (emptyState != null)
                emptyState.SetActive(true);
        }

        public void Bind(
            EquipmentInstanceData item,
            EquipmentDefinition definition,
            EquipmentInstanceData equippedItem,
            EquipmentDefinition equippedDefinition,
            string ownerHeroId,
            bool isEquippedBySelectedHero,
            Action<string> equipCallback,
            Action<string, bool> lockCallback,
            Action closeCallback)
        {
            selectedItem = item;
            onEquipRequested = equipCallback;
            onLockRequested = lockCallback;
            onCloseRequested = closeCallback;

            bool hasItem = item != null;
            if (detailsContent != null)
                detailsContent.SetActive(hasItem);
            if (emptyState != null)
                emptyState.SetActive(!hasItem);
            if (!hasItem)
                return;

            Color rarityColor = RarityPalette.Accent(item.Rarity);
            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }
            if (rarityFrameImage != null)
                rarityFrameImage.color = rarityColor;
            if (itemNameText != null)
            {
                itemNameText.text = EquipmentUIFormatter.FormatItemName(definition, item);
                itemNameText.color = RarityPalette.Text(item.Rarity);
            }
            if (classificationText != null)
                classificationText.text = EquipmentUIFormatter.FormatClassification(definition, item);
            if (descriptionText != null)
                descriptionText.text = EquipmentUIFormatter.FormatDescription(definition);
            if (selectedStatsText != null)
                selectedStatsText.text = EquipmentUIFormatter.FormatStatsMultiline(definition, item);
            if (ownershipText != null)
            {
                ownershipText.text = EquipmentUIFormatter.FormatOwnership(ownerHeroId, isEquippedBySelectedHero);
                ownershipText.gameObject.SetActive(!string.IsNullOrWhiteSpace(ownershipText.text));
            }

            bool hasDifferentEquippedItem = equippedItem != null && equippedItem.InstanceId != item.InstanceId;
            if (comparisonSection != null)
                comparisonSection.SetActive(hasDifferentEquippedItem);

            if (hasDifferentEquippedItem)
            {
                if (equippedItemNameText != null)
                {
                    equippedItemNameText.text = EquipmentUIFormatter.FormatItemName(equippedDefinition, equippedItem);
                    equippedItemNameText.color = RarityPalette.Text(equippedItem.Rarity);
                }
                if (equippedStatsText != null)
                    equippedStatsText.text = EquipmentUIFormatter.FormatStatsMultiline(equippedDefinition, equippedItem);
                if (differenceText != null)
                    differenceText.text = EquipmentUIFormatter.FormatComparison(
                        definition,
                        item,
                        equippedDefinition,
                        equippedItem);
            }

            if (equipActionText != null)
                equipActionText.text = isEquippedBySelectedHero ? "Equipped" : !string.IsNullOrWhiteSpace(ownerHeroId) ? "Transfer" : "Equip";
            if (equipButton != null)
                equipButton.interactable = !isEquippedBySelectedHero;

            if (lockActionText != null)
                lockActionText.text = item.IsLocked ? "Unlock" : "Lock";
            if (lockButton != null)
                lockButton.interactable = true;
        }

        private void HandleEquipClicked()
        {
            if (selectedItem == null || string.IsNullOrWhiteSpace(selectedItem.InstanceId))
                return;

            onEquipRequested?.Invoke(selectedItem.InstanceId);
        }

        private void HandleLockClicked()
        {
            if (selectedItem == null || string.IsNullOrWhiteSpace(selectedItem.InstanceId))
                return;

            onLockRequested?.Invoke(selectedItem.InstanceId, !selectedItem.IsLocked);
        }

        private void HandleCloseClicked()
        {
            onCloseRequested?.Invoke();
        }
    }
}
