using System;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Forge
{
    public sealed class ForgeAffixEntryUI : MonoBehaviour
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private TMP_Text affixText;
        [SerializeField] private GameObject selectedIndicator;
        private int index;
        private Action<int> onSelected;

        public void Bind(EquipmentAffixData affix, int affixIndex, bool selected, Action<int> selectedCallback)
        {
            index = affixIndex;
            onSelected = selectedCallback;
            if (affixText != null)
                affixText.text = affix != null ? EquipmentUIFormatter.FormatStat(affix.StatType, affix.Value) : "Afijo no válido";
            if (selectedIndicator != null) selectedIndicator.SetActive(selected);
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClicked);
                selectButton.onClick.AddListener(HandleClicked);
                selectButton.interactable = selectedCallback != null && affix != null && affix.IsValid;
            }
        }

        private void HandleClicked() => onSelected?.Invoke(index);
        private void OnDestroy() { if (selectButton != null) selectButton.onClick.RemoveListener(HandleClicked); }
    }
}
