using System;
using IdleHeroFortress.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class HeroCollectionEntryUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Button selectButton;
        [SerializeField] private Button upgradeButton;

        private HeroDefinition heroDefinition;
        private Action<HeroDefinition> onSelected;
        private Action<HeroDefinition> onUpgradeRequested;

        private void Awake()
        {
            if (selectButton != null)
                selectButton.onClick.AddListener(HandleSelectClick);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(HandleUpgradeClick);
        }

        private void OnDestroy()
        {
            if (selectButton != null)
                selectButton.onClick.RemoveListener(HandleSelectClick);

            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(HandleUpgradeClick);
        }

        public void Initialize(
            HeroDefinition definition,
            int level,
            Action<HeroDefinition> selectedCallback
        )
        {
            Initialize(definition, level, selectedCallback, null);
        }

        public void Initialize(
            HeroDefinition definition,
            int level,
            Action<HeroDefinition> selectedCallback,
            Action<HeroDefinition> upgradeCallback
        )
        {
            heroDefinition = definition;
            onSelected = selectedCallback;
            onUpgradeRequested = upgradeCallback;

            if (heroNameText != null)
                heroNameText.text = definition != null ? definition.HeroName : "Unknown Hero";

            if (levelText != null)
                levelText.text = $"Lv. {Mathf.Max(1, level)}";

            if (portraitImage != null)
            {
                portraitImage.sprite = definition != null ? definition.Portrait : null;
                portraitImage.enabled = portraitImage.sprite != null;
            }
        }

        private void HandleSelectClick()
        {
            if (heroDefinition != null)
                onSelected?.Invoke(heroDefinition);
        }

        private void HandleUpgradeClick()
        {
            if (heroDefinition != null)
                onUpgradeRequested?.Invoke(heroDefinition);
        }
    }
}
