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
        private GameObject overlay;
        private ScrollRect detailsScroll;

        internal void InitializeOverlay(Transform parent)
        {
            if (overlay != null) return;
            var shade = ProfileScreen.Box(parent, "ItemDetailsOverlay", 0, 0, 0, 0, new Color32(6, 17, 27, 212));
            overlay = shade.gameObject;
            Stretch(shade.rectTransform, 0, 0);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(HandleCloseClicked);

            var panel = (RectTransform)transform;
            panel.SetParent(shade.transform, false);
            Stretch(panel, 30, 30);
            GetComponent<VerticalLayoutGroup>().enabled = false;
            var actions = (RectTransform)equipButton.transform.parent;
            actions.SetParent(panel, false);
            actions.anchorMin = Vector2.zero;
            actions.anchorMax = Vector2.right;
            actions.offsetMin = new Vector2(20, 18);
            actions.offsetMax = new Vector2(-20, 94);
            var buttons = actions.GetComponent<HorizontalLayoutGroup>();
            buttons.childControlWidth = buttons.childControlHeight = true;
            buttons.spacing = 16;
            closeButton.GetComponentInChildren<TMP_Text>(true).text = "Cerrar";

            var viewport = new GameObject("DetailsViewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.AddComponent<Image>().color = Color.clear;
            viewport.transform.SetParent(panel, false);
            var clip = (RectTransform)viewport.transform;
            Stretch(clip, 24, 20);
            clip.offsetMin = new Vector2(24, 112);
            var content = (RectTransform)detailsContent.transform;
            content.SetParent(clip, false);
            content.anchorMin = Vector2.up;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.up;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            detailsScroll = viewport.AddComponent<ScrollRect>();
            detailsScroll.content = content;
            detailsScroll.viewport = clip;
            detailsScroll.horizontal = false;
            detailsScroll.movementType = ScrollRect.MovementType.Clamped;
            detailsScroll.scrollSensitivity = 45;
            detailsContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = detailsContent.GetComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.spacing = 14;
            var comparison = comparisonSection.GetComponent<VerticalLayoutGroup>();
            comparison.childControlHeight = true;
            comparison.spacing = 10;
            descriptionText.GetComponent<LayoutElement>().preferredHeight = -1;
            foreach (var label in detailsContent.GetComponentsInChildren<TMP_Text>(true))
            {
                label.fontSize = 27;
                label.enableAutoSizing = false;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.raycastTarget = false;
            }
            var header = itemNameText.transform.parent;
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 116;
            ProfileScreen.Place(rarityFrameImage.rectTransform, header, 0, 8, 100, 100);
            ProfileScreen.Place(iconImage.rectTransform, header, 6, 14, 88, 88);
            ProfileScreen.Place(itemNameText.rectTransform, header, 120, 8, 830, 52);
            ProfileScreen.Place(classificationText.rectTransform, header, 120, 64, 830, 48);
            itemNameText.fontSize = 33;
            classificationText.fontSize = 24;
            overlay.SetActive(false);
        }

        private static void Stretch(RectTransform rect, int x, int y)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(x, y);
            rect.offsetMax = new Vector2(-x, -y);
        }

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
            if (overlay != null) overlay.SetActive(false);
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
            if (overlay != null && item != null && !overlay.activeSelf)
            {
                overlay.SetActive(true);
                detailsScroll.verticalNormalizedPosition = 1f;
            }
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
                equipActionText.text = isEquippedBySelectedHero ? "Equipado" : !string.IsNullOrWhiteSpace(ownerHeroId) ? "Transferir" : "Equipar";
            if (equipButton != null)
                equipButton.interactable = !isEquippedBySelectedHero;

            if (lockActionText != null)
                lockActionText.text = item.IsLocked ? "Desbloquear" : "Bloquear";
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
