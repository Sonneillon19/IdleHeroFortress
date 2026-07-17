using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    public sealed class EquipmentInventoryEntryUI : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text slotAndRarityText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private GameObject equippedIndicator;
        [SerializeField] private GameObject lockedIndicator;
        [SerializeField] private Button actionButton;

        private EquipmentInstanceData item;
        private Action<string> onEquipRequested;

        private void Awake()
        {
            if (actionButton != null)
                actionButton.onClick.AddListener(HandleActionClicked);
        }

        private void OnDestroy()
        {
            if (actionButton != null)
                actionButton.onClick.RemoveListener(HandleActionClicked);
        }

        public void Bind(
            EquipmentInstanceData instance,
            EquipmentDefinition definition,
            bool isEquippedBySelectedHero,
            bool isEquippedByAnotherHero,
            Action<string> equipCallback)
        {
            item = instance;
            onEquipRequested = equipCallback;

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (nameText != null)
                nameText.text = EquipmentUIFormatter.FormatItemName(definition, instance);

            if (slotAndRarityText != null)
            {
                string slot = definition != null ? definition.Slot.ToString() : "Unknown Slot";
                string rarity = instance != null ? instance.Rarity.ToString() : "Unknown";
                slotAndRarityText.text = $"{slot}  •  {rarity}";
            }

            if (statsText != null)
                statsText.text = EquipmentUIFormatter.FormatStats(definition != null ? definition.BaseStats : null);

            if (equippedIndicator != null)
                equippedIndicator.SetActive(isEquippedBySelectedHero);

            if (lockedIndicator != null)
                lockedIndicator.SetActive(instance != null && instance.IsLocked);

            if (actionText != null)
                actionText.text = isEquippedBySelectedHero ? "Equipped" : "Equip";

            if (actionButton != null)
            {
                actionButton.interactable = instance != null && !isEquippedBySelectedHero;
                actionButton.gameObject.SetActive(true);
            }

            if (isEquippedByAnotherHero && actionText != null)
                actionText.text = "Transfer";
        }

        private void HandleActionClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId))
                return;

            onEquipRequested?.Invoke(item.InstanceId);
        }
    }
}
