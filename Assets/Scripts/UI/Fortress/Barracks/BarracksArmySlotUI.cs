using System;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    public sealed class BarracksArmySlotUI : MonoBehaviour
    {
        [Header("Labels")]
        [SerializeField] private TMP_Text slotTitleText;
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text statusText;

        [Header("Visuals")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject selectedIndicator;

        [Header("Buttons")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Button removeButton;

        private int slotIndex;
        private Action<int> onSelected;
        private Action<int> onRemoveRequested;

        private void Awake()
        {
            if (selectButton != null)
                selectButton.onClick.AddListener(HandleSelectClicked);

            if (removeButton != null)
                removeButton.onClick.AddListener(HandleRemoveClicked);
        }

        private void OnDestroy()
        {
            if (selectButton != null)
                selectButton.onClick.RemoveListener(HandleSelectClicked);

            if (removeButton != null)
                removeButton.onClick.RemoveListener(HandleRemoveClicked);
        }

        public void Initialize(
            ArmySlot slot,
            HeroDefinition heroDefinition,
            bool isSelected,
            Action<int> selectedCallback,
            Action<int> removeRequestedCallback,
            bool available = true)
        {
            if (slot == null)
                return;

            slotIndex = slot.SlotIndex;
            onSelected = selectedCallback;
            onRemoveRequested = removeRequestedCallback;

            if (selectButton != null)
                selectButton.interactable = available && !slot.Locked;

            if (selectedIndicator != null)
                selectedIndicator.SetActive(isSelected);

            bool hasHero = heroDefinition != null;
            if (slotTitleText != null)
                slotTitleText.text = slot.Locked ? "Bloqueado" : hasHero && heroDefinition.Portrait == null
                    ? heroDefinition.HeroName : !hasHero && available ? "+" : string.Empty;

            if (heroNameText != null)
            {
                heroNameText.text = hasHero ? heroDefinition.HeroName : "Empty";
                heroNameText.color = hasHero ? RarityPalette.Text(heroDefinition.CurrentRarity) : Color.white;
            }

            if (levelText != null)
                levelText.text = hasHero ? $"Lv. {GetHeroLevel(heroDefinition.HeroId)}" : "-";

            if (statusText != null)
            {
                if (slot.Locked)
                    statusText.text = "Locked";
                else
                    statusText.text = hasHero ? "Equipped" : "Available";
            }

            if (portraitImage != null)
            {
                portraitImage.sprite = hasHero ? heroDefinition.Portrait : null;
                portraitImage.color = Color.white;
                portraitImage.enabled = hasHero && heroDefinition.Portrait != null;
            }

            if (removeButton != null)
                removeButton.interactable = hasHero && !slot.Locked;
        }

        private int GetHeroLevel(string heroId)
        {
            SaveData saveData = SaveManager.Instance != null
                ? SaveManager.Instance.CurrentSave
                : null;

            if (saveData == null)
                return 1;

            HeroProgressData progress = saveData.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void HandleSelectClicked()
        {
            onSelected?.Invoke(slotIndex);
        }

        private void HandleRemoveClicked()
        {
            onRemoveRequested?.Invoke(slotIndex);
        }
    }
}
