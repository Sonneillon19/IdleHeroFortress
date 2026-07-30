using System;
using IdleHeroFortress.Progression.Territories;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperTerritoryRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private Button unlockButton;
        [SerializeField] private Button activateButton;

        private TerritoryDefinition definition;
        private Action<string, bool> operationRequested;

        public void Bind(TerritoryDefinition territory, Action<string, bool> callback)
        {
            definition = territory;
            operationRequested = callback;
            unlockButton?.onClick.RemoveAllListeners();
            activateButton?.onClick.RemoveAllListeners();
            unlockButton?.onClick.AddListener(() => Request(false));
            activateButton?.onClick.AddListener(() => Request(true));
            RefreshState();
        }

        public void RefreshState()
        {
            if (definition == null) return;
            TerritoryManager manager = TerritoryManager.Instance;
            bool unlocked = manager != null && manager.IsUnlocked(definition.TerritoryId);
            bool active = manager != null && manager.ActiveTerritory == definition;
            var progress = manager?.GetProgress(definition.TerritoryId);

            if (nameText != null) nameText.text = definition.DisplayName;
            if (stateText != null) stateText.text = active ? "ACTIVE" : unlocked ? "Unlocked" : "Locked";
            if (waveText != null) waveText.text = progress != null ? $"Wave {progress.CurrentWave:N0} / Best {progress.HighestWaveReached:N0}" : "No progress";
            if (unlockButton != null) unlockButton.interactable = !unlocked;
            if (activateButton != null) activateButton.interactable = unlocked && !active;
        }

        private void Request(bool activate)
        {
            if (definition != null)
                operationRequested?.Invoke(definition.TerritoryId, activate);
        }
    }
}
