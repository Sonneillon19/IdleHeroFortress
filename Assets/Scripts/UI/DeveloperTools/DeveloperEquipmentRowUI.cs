using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperEquipmentRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Dropdown rarityDropdown;
        [SerializeField] private TMP_InputField levelInput;
        [SerializeField] private TMP_InputField seedInput;
        [SerializeField] private Button generateButton;

        private readonly List<EquipmentRarity> rarityOptions = new();
        private EquipmentDefinition definition;
        private Action<string, EquipmentRarity, int, int?> callback;

        public void Bind(
            EquipmentDefinition equipment,
            Action<string, EquipmentRarity, int, int?> generateCallback)
        {
            definition = equipment;
            callback = generateCallback;

            if (nameText != null)
            {
                nameText.text =
                    $"{definition.DisplayName}\n" +
                    $"<size=70%>{definition.EquipmentId} · {definition.Slot}</size>";
            }

            ConfigureRarityDropdown();

            if (levelInput != null && string.IsNullOrWhiteSpace(levelInput.text))
                levelInput.text = "1";

            generateButton?.onClick.RemoveAllListeners();
            generateButton?.onClick.AddListener(Generate);
        }

        private void ConfigureRarityDropdown()
        {
            if (rarityDropdown == null)
                return;

            rarityOptions.Clear();
            rarityOptions.AddRange((EquipmentRarity[])Enum.GetValues(typeof(EquipmentRarity)));

            List<string> labels = new(rarityOptions.Count);
            for (int i = 0; i < rarityOptions.Count; i++)
                labels.Add(rarityOptions[i].ToString());

            rarityDropdown.ClearOptions();
            rarityDropdown.AddOptions(labels);

            int defaultIndex = rarityOptions.IndexOf(definition.BaseRarity);
            rarityDropdown.SetValueWithoutNotify(defaultIndex >= 0 ? defaultIndex : 0);
            rarityDropdown.RefreshShownValue();
        }

        private void Generate()
        {
            int level = levelInput != null && int.TryParse(levelInput.text, out int parsedLevel)
                ? Mathf.Max(1, parsedLevel)
                : 1;

            int? seed = seedInput != null && int.TryParse(seedInput.text, out int parsedSeed)
                ? parsedSeed
                : null;

            EquipmentRarity rarity = definition.BaseRarity;
            if (rarityDropdown != null && rarityOptions.Count > 0)
            {
                int selectedIndex = Mathf.Clamp(
                    rarityDropdown.value,
                    0,
                    rarityOptions.Count - 1);

                rarity = rarityOptions[selectedIndex];
            }

            callback?.Invoke(definition.EquipmentId, rarity, level, seed);
        }
    }
}
