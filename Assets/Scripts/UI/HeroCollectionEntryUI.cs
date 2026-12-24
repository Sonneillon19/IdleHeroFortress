using System;
using IdleHeroFortress.Characters;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class HeroCollectionEntryUI : MonoBehaviour, IPointerDownHandler
    {
        [Header("UI")]
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Button selectButton;
        [SerializeField] private Button upgradeButton;

        [Header("Expedition Roster (Optional)")]
        [SerializeField] private Button rosterButton;
        [SerializeField] private TMP_Text rosterButtonText;
        [SerializeField] private GameObject rosterSelectedIndicator;

        private HeroDefinition heroDefinition;
        private Action<HeroDefinition> onSelected;
        private Action<HeroDefinition> onUpgradeRequested;
        private Action<HeroDefinition> onRosterToggleRequested;
        private bool selectionTriggeredOnPointerDown;

        private void Awake()
        {
            selectButton?.onClick.AddListener(HandleSelectClick);
            upgradeButton?.onClick.AddListener(HandleUpgradeClick);
            rosterButton?.onClick.AddListener(HandleRosterClick);
        }

        private void OnDestroy()
        {
            selectButton?.onClick.RemoveListener(HandleSelectClick);
            upgradeButton?.onClick.RemoveListener(HandleUpgradeClick);
            rosterButton?.onClick.RemoveListener(HandleRosterClick);
        }

        public void Initialize(HeroDefinition definition, int level, Action<HeroDefinition> selectedCallback)
            => Initialize(definition, level, selectedCallback, null, null, false, true);

        public void Initialize(HeroDefinition definition, int level,
            Action<HeroDefinition> selectedCallback, Action<HeroDefinition> upgradeCallback)
            => Initialize(definition, level, selectedCallback, upgradeCallback, null, false, true);

        public void Initialize(
            HeroDefinition definition,
            int level,
            Action<HeroDefinition> selectedCallback,
            Action<HeroDefinition> upgradeCallback,
            Action<HeroDefinition> rosterToggleCallback,
            bool isInRoster,
            bool canAddToRoster)
        {
            heroDefinition = definition;
            onSelected = selectedCallback;
            onUpgradeRequested = upgradeCallback;
            onRosterToggleRequested = rosterToggleCallback;

            if (heroNameText != null)
            {
                heroNameText.text = definition != null ? definition.HeroName : "Unknown Hero";
                heroNameText.color = definition != null ? RarityPalette.Text(definition.Rarity) : Color.white;
            }
            if (levelText != null)
            {
                levelText.text = $"Lv. {Mathf.Max(1, level)}";
                if (definition != null)
                    levelText.text += $" · {RarityPalette.HeroLabel(definition.Rarity)}";
            }
            if (portraitImage != null)
            {
                portraitImage.sprite = definition != null ? definition.Portrait : null;
                portraitImage.color = definition != null ? definition.VisualTint : Color.white;
                portraitImage.enabled = portraitImage.sprite != null;
            }

            if (rosterSelectedIndicator != null) rosterSelectedIndicator.SetActive(isInRoster);
            if (rosterButtonText != null) rosterButtonText.text = isInRoster ? "Remove" : "Add";
            if (rosterButton != null)
            {
                rosterButton.gameObject.SetActive(rosterToggleCallback != null);
                rosterButton.interactable = isInRoster || canAddToRoster;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;

            if (selectButton == null || !selectButton.interactable || heroDefinition == null)
                return;

            selectionTriggeredOnPointerDown = true;
            onSelected?.Invoke(heroDefinition);
        }

        private void HandleSelectClick()
        {
            if (selectionTriggeredOnPointerDown)
            {
                selectionTriggeredOnPointerDown = false;
                return;
            }

            if (heroDefinition != null)
                onSelected?.Invoke(heroDefinition);
        }

        private void HandleUpgradeClick()
        {
            if (heroDefinition != null)
                onUpgradeRequested?.Invoke(heroDefinition);
        }

        private void HandleRosterClick()
        {
            if (heroDefinition != null)
                onRosterToggleRequested?.Invoke(heroDefinition);
        }
    }
}
