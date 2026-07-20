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
        [SerializeField] private Image rarityFrameImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text slotAndRarityText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text ownershipText;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private TMP_Text lockActionText;
        [SerializeField] private GameObject equippedIndicator;
        [SerializeField] private GameObject lockedIndicator;
        [SerializeField] private Button actionButton;
        [SerializeField] private Button lockButton;

        private EquipmentInstanceData item;
        private Action<string> onEquipRequested;
        private Action<string, bool> onLockRequested;

        private void Awake()
        {
            if (actionButton != null)
                actionButton.onClick.AddListener(HandleActionClicked);
            if (lockButton != null)
                lockButton.onClick.AddListener(HandleLockClicked);
        }

        private void OnDestroy()
        {
            if (actionButton != null)
                actionButton.onClick.RemoveListener(HandleActionClicked);
            if (lockButton != null)
                lockButton.onClick.RemoveListener(HandleLockClicked);
        }

        public void Bind(
            EquipmentInstanceData instance,
            EquipmentDefinition definition,
            bool isEquippedBySelectedHero,
            string ownerHeroId,
            Action<string> equipCallback,
            Action<string, bool> lockCallback)
        {
            item = instance;
            onEquipRequested = equipCallback;
            onLockRequested = lockCallback;

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            Color rarityColor = EquipmentUIFormatter.GetRarityColor(instance != null ? instance.Rarity : EquipmentRarity.Common);
            if (rarityFrameImage != null)
                rarityFrameImage.color = rarityColor;

            if (nameText != null)
            {
                nameText.text = EquipmentUIFormatter.FormatItemName(definition, instance);
                nameText.color = rarityColor;
            }

            if (slotAndRarityText != null)
            {
                string slot = definition != null ? definition.Slot.ToString() : "Unknown Slot";
                string rarity = instance != null ? instance.Rarity.ToString() : "Unknown";
                slotAndRarityText.text = $"{slot}  •  {rarity}";
            }

            if (statsText != null)
                statsText.text = EquipmentUIFormatter.FormatStats(definition != null ? definition.BaseStats : null);

            if (ownershipText != null)
            {
                ownershipText.text = EquipmentUIFormatter.FormatOwnership(ownerHeroId, isEquippedBySelectedHero);
                ownershipText.gameObject.SetActive(!string.IsNullOrWhiteSpace(ownershipText.text));
            }

            if (equippedIndicator != null)
                equippedIndicator.SetActive(isEquippedBySelectedHero);

            bool isLocked = instance != null && instance.IsLocked;
            if (lockedIndicator != null)
                lockedIndicator.SetActive(isLocked);

            if (actionText != null)
                actionText.text = isEquippedBySelectedHero ? "Equipped" : !string.IsNullOrWhiteSpace(ownerHeroId) ? "Transfer" : "Equip";

            if (actionButton != null)
            {
                actionButton.interactable = instance != null && !isEquippedBySelectedHero;
                actionButton.gameObject.SetActive(true);
            }

            if (lockActionText != null)
                lockActionText.text = isLocked ? "Unlock" : "Lock";

            if (lockButton != null)
                lockButton.interactable = instance != null;
        }

        private void HandleActionClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId))
                return;

            onEquipRequested?.Invoke(item.InstanceId);
        }

        private void HandleLockClicked()
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId))
                return;

            onLockRequested?.Invoke(item.InstanceId, !item.IsLocked);
        }
    }
}
