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

        private HeroDefinition heroDefinition;
        private Action<HeroDefinition> onSelected;

        private void Awake()
        {
            if (selectButton != null)
            {
                selectButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClick);
            }
        }

        public void Initialize(
            HeroDefinition definition,
            int level,
            Action<HeroDefinition> selectedCallback
        )
        {
            heroDefinition = definition;
            onSelected = selectedCallback;

            if (heroNameText != null)
                heroNameText.text = definition.HeroName;

            if (levelText != null)
                levelText.text = $"Lv. {level}";

            if (portraitImage != null)
            {
                portraitImage.sprite = definition.Portrait;
                portraitImage.enabled = definition.Portrait != null;
            }
        }

        private void HandleClick()
        {
            if (heroDefinition == null)
                return;

            onSelected?.Invoke(heroDefinition);
        }
    }
}