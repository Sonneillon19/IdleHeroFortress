using System;
using IdleHeroFortress.Loot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperLootRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_InputField rollsInput;
        [SerializeField] private TMP_InputField seedInput;
        [SerializeField] private Button resolveButton;
        [SerializeField] private Button grantButton;

        private LootTable table;
        private Action<LootTable, int, int?, bool> callback;

        public void Bind(LootTable lootTable, Action<LootTable, int, int?, bool> operationCallback)
        {
            table = lootTable;
            callback = operationCallback;
            if (nameText != null)
                nameText.text = table != null ? table.DisplayName : "Missing Loot Table";
            if (rollsInput != null && string.IsNullOrWhiteSpace(rollsInput.text)) rollsInput.text = "1";
            resolveButton?.onClick.RemoveAllListeners();
            grantButton?.onClick.RemoveAllListeners();
            resolveButton?.onClick.AddListener(() => Invoke(false));
            grantButton?.onClick.AddListener(() => Invoke(true));
        }

        private void Invoke(bool grant)
        {
            int rolls = 1;
            if (rollsInput != null && int.TryParse(rollsInput.text, out int parsed)) rolls = Mathf.Max(1, parsed);
            int? seed = null;
            if (seedInput != null && int.TryParse(seedInput.text, out int parsedSeed)) seed = parsedSeed;
            callback?.Invoke(table, rolls, seed, grant);
        }
    }
}
