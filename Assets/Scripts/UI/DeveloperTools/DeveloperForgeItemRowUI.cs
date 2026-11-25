using System;
using IdleHeroFortress.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperForgeItemRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_InputField affixIndexInput;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button refineButton;
        [SerializeField] private Button salvageButton;

        private EquipmentInstanceData item;
        private Action<string, ForgeDeveloperOperation, int> callback;

        public void Bind(EquipmentInstanceData equipmentItem, Action<string, ForgeDeveloperOperation, int> operationCallback)
        {
            item = equipmentItem;
            callback = operationCallback;
            RefreshState();
            if (affixIndexInput != null && string.IsNullOrWhiteSpace(affixIndexInput.text)) affixIndexInput.text = "0";
            upgradeButton?.onClick.RemoveAllListeners();
            refineButton?.onClick.RemoveAllListeners();
            salvageButton?.onClick.RemoveAllListeners();
            upgradeButton?.onClick.AddListener(() => Invoke(ForgeDeveloperOperation.Upgrade));
            refineButton?.onClick.AddListener(() => Invoke(ForgeDeveloperOperation.Refine));
            salvageButton?.onClick.AddListener(() => Invoke(ForgeDeveloperOperation.Salvage));
        }

        public void RefreshState()
        {
            if (summaryText == null) return;
            if (item == null) { summaryText.text = "Missing item"; return; }
            summaryText.text = $"{item.DefinitionId}\nLv. {item.Level} · {item.Rarity} · Affixes {item.Affixes?.Count ?? 0}";
        }

        private void Invoke(ForgeDeveloperOperation operation)
        {
            int affixIndex = 0;
            if (affixIndexInput != null && int.TryParse(affixIndexInput.text, out int parsed)) affixIndex = Mathf.Max(0, parsed);
            callback?.Invoke(item?.InstanceId, operation, affixIndex);
        }
    }

    public enum ForgeDeveloperOperation
    {
        Upgrade,
        Refine,
        Salvage
    }
}
