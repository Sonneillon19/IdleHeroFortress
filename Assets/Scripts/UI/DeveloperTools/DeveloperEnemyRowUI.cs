using System;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperEnemyRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text validationText;
        [SerializeField] private TMP_InputField quantityInput;
        [SerializeField] private TMP_InputField waveInput;
        [SerializeField] private TMP_Dropdown encounterTypeDropdown;
        [SerializeField] private Button spawnButton;
        [SerializeField] private Button validateButton;

        private EnemyDefinition definition;
        private Action<string, EncounterType, int, int> spawnCallback;
        private Action<EnemyDefinition, TMP_Text> validateCallback;

        public void Bind(
            EnemyDefinition enemyDefinition,
            Action<string, EncounterType, int, int> onSpawn,
            Action<EnemyDefinition, TMP_Text> onValidate)
        {
            definition = enemyDefinition;
            spawnCallback = onSpawn;
            validateCallback = onValidate;

            if (quantityInput != null && string.IsNullOrWhiteSpace(quantityInput.text))
                quantityInput.text = "1";

            if (waveInput != null && string.IsNullOrWhiteSpace(waveInput.text))
                waveInput.text = "1";

            ConfigureDropdown();

            spawnButton?.onClick.RemoveAllListeners();
            validateButton?.onClick.RemoveAllListeners();
            spawnButton?.onClick.AddListener(SpawnRequested);
            validateButton?.onClick.AddListener(() => validateCallback?.Invoke(definition, validationText));

            RefreshState();
        }

        public void RefreshState()
        {
            if (definition == null)
                return;

            if (nameText != null)
            {
                nameText.text =
                    $"{definition.DisplayName}\n" +
                    $"<size=70%>{definition.EnemyId} · Base HP {definition.MaxHealth:N0} · " +
                    $"{(definition.IsBoss ? "BOSS" : "NORMAL")}</size>";
            }
        }

        public void SetValidation(string message, bool valid)
        {
            if (validationText == null)
                return;

            validationText.text = valid ? "VALID" : message;
        }

        private void ConfigureDropdown()
        {
            if (encounterTypeDropdown == null)
                return;

            encounterTypeDropdown.ClearOptions();
            encounterTypeDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Normal",
                "Elite",
                "Boss"
            });

            encounterTypeDropdown.value = definition != null && definition.IsBoss ? 2 : 0;
            encounterTypeDropdown.RefreshShownValue();
        }

        private void SpawnRequested()
        {
            if (definition == null)
                return;

            int quantity = ReadInt(quantityInput, 1, 1, 50);
            int wave = ReadInt(waveInput, 1, 1, int.MaxValue);
            EncounterType type = encounterTypeDropdown != null
                ? encounterTypeDropdown.value switch
                {
                    1 => EncounterType.EliteCombat,
                    2 => EncounterType.BossCombat,
                    _ => EncounterType.NormalCombat
                }
                : EncounterType.NormalCombat;

            spawnCallback?.Invoke(definition.EnemyId, type, wave, quantity);
        }

        private static int ReadInt(TMP_InputField input, int fallback, int min, int max)
        {
            if (input == null || !int.TryParse(input.text, out int value))
                return fallback;

            return Mathf.Clamp(value, min, max);
        }
    }
}
