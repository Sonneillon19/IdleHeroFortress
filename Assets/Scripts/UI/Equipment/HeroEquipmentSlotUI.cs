using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    public sealed class HeroEquipmentSlotUI : MonoBehaviour
    {
        [Header("Slot")]
        [SerializeField] private EquipmentSlot slot;

        [Header("Presentation")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text slotNameText;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private Button unequipButton;

        private Action<EquipmentSlot> onUnequipRequested;

        public EquipmentSlot Slot => slot;

        private void Awake()
        {
            if (unequipButton != null)
                unequipButton.onClick.AddListener(HandleUnequipClicked);
        }

        private void OnDestroy()
        {
            if (unequipButton != null)
                unequipButton.onClick.RemoveListener(HandleUnequipClicked);
        }

        public void Bind(
            EquipmentInstanceData item,
            EquipmentDefinition definition,
            Action<EquipmentSlot> unequipCallback)
        {
            onUnequipRequested = unequipCallback;

            if (slotNameText != null)
                slotNameText.text = EquipmentUIFormatter.SlotLabel(slot);

            bool hasItem = item != null && definition != null;

            if (iconImage != null)
            {
                iconImage.sprite = hasItem ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (itemNameText != null)
            {
                itemNameText.text = hasItem ? EquipmentUIFormatter.FormatItemName(definition, item) : "Sin equipar";
                itemNameText.color = hasItem ? RarityPalette.Text(item.Rarity) : Color.white;
            }

            if (statsText != null)
                statsText.text = hasItem ? EquipmentUIFormatter.FormatStats(definition, item) : "";

            if (unequipButton != null)
                unequipButton.gameObject.SetActive(hasItem);
        }

        private void HandleUnequipClicked()
        {
            if (slot == EquipmentSlot.None)
                return;

            onUnequipRequested?.Invoke(slot);
        }
    }
}
