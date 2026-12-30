using System;
using IdleHeroFortress.Economy.Resources;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperResourceRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_InputField valueInput;
        [SerializeField] private Button addButton;
        [SerializeField] private Button setButton;

        private ResourceType resourceType;
        private Action<ResourceType, long, bool> operationRequested;

        public void Bind(ResourceType type, Action<ResourceType, long, bool> callback)
        {
            resourceType = type;
            operationRequested = callback;
            if (nameText != null) nameText.text = type.ToString();
            if (valueInput != null)
            {
                if (type == ResourceType.Gold) valueInput.characterLimit = 19;
                if (string.IsNullOrWhiteSpace(valueInput.text)) valueInput.text = "1000";
            }

            addButton?.onClick.RemoveAllListeners();
            setButton?.onClick.RemoveAllListeners();
            addButton?.onClick.AddListener(() => Request(false));
            setButton?.onClick.AddListener(() => Request(true));
            RefreshAmount();
        }

        public void RefreshAmount()
        {
            long amount = ResourceSystem.Instance != null ? ResourceSystem.Instance.GetAmount(resourceType) : 0;
            if (amountText != null) amountText.text = amount.ToString("N0");
        }

        private void Request(bool setExact)
        {
            if (valueInput == null || !long.TryParse(valueInput.text, out long value))
                return;
            operationRequested?.Invoke(resourceType, value, setExact);
        }
    }
}
