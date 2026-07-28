using System;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Forge
{
    public sealed class ForgeInventoryEntryUI : MonoBehaviour
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private GameObject selectedIndicator;

        private string instanceId;
        private Action<string> onSelected;

        public void Bind(EquipmentInstanceData item, EquipmentDefinition definition, bool isEquipped,
            bool isSelected, Action<string> selectedCallback)
        {
            instanceId = item != null ? item.InstanceId : string.Empty;
            onSelected = selectedCallback;

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (nameText != null)
                nameText.text = definition != null ? definition.DisplayName : "Unknown Equipment";
            if (levelText != null)
                levelText.text = item != null ? $"Lv. {Mathf.Max(1, item.Level)} · {item.Rarity}" : string.Empty;
            if (stateText != null)
                stateText.text = item == null ? string.Empty : isEquipped ? "EQUIPPED" : item.IsLocked ? "LOCKED" : string.Empty;
            if (selectedIndicator != null)
                selectedIndicator.SetActive(isSelected);

            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleSelected);
                selectButton.onClick.AddListener(HandleSelected);
                selectButton.interactable = item != null;
            }
        }

        private void HandleSelected()
        {
            if (!string.IsNullOrWhiteSpace(instanceId))
                onSelected?.Invoke(instanceId);
        }

        private void OnDestroy()
        {
            if (selectButton != null)
                selectButton.onClick.RemoveListener(HandleSelected);
        }
    }
}
