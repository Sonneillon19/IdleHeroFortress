using System;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Meta
{
    public sealed class TerritoryMetaNodeEntryUI : MonoBehaviour
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject lockedIndicator;
        [SerializeField] private GameObject selectedIndicator;

        private TerritoryMetaNodeDefinition definition;
        private Action<TerritoryMetaNodeDefinition> onSelected;

        public void Bind(TerritoryMetaNodeDefinition node, int level, long cost, bool unlocked, bool selected, Action<TerritoryMetaNodeDefinition> callback)
        {
            definition = node;
            onSelected = callback;

            if (iconImage != null)
            {
                iconImage.sprite = node != null ? node.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }
            if (nameText != null) nameText.text = node != null ? node.DisplayName : "Unknown Node";
            if (levelText != null) levelText.text = node != null ? $"Nv. {level}/{node.MaxLevel}" : string.Empty;
            if (costText != null) costText.text = node != null && level < node.MaxLevel ? ResourceAmountFormatter.FormatAmount(cost) : "Máx.";
            if (lockedIndicator != null) lockedIndicator.SetActive(!unlocked);
            if (selectedIndicator != null) selectedIndicator.SetActive(selected);
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleSelected);
                selectButton.onClick.AddListener(HandleSelected);
            }
        }

        private void HandleSelected() => onSelected?.Invoke(definition);
    }
}
