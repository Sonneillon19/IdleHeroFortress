using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Territories
{
    public sealed class TerritorySelectionScreen : UIScreen
    {
        [Header("List")]
        [SerializeField] private Transform content;
        [SerializeField] private TerritorySelectionEntryUI entryPrefab;

        [Header("Controls")]
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text feedbackText;

        private readonly List<TerritorySelectionEntryUI> entries = new();

        protected override void OnInitialize()
        {
            closeButton?.onClick.AddListener(CloseRequested);
        }

        protected override void OnOpen()
        {
            EventBus.Subscribe<TerritoryUnlockedEvent>(HandleUnlocked);
            EventBus.Subscribe<TerritoryProgressChangedEvent>(HandleProgress);
            BuildEntriesIfNeeded();
        }

        protected override void OnClose()
        {
            EventBus.Unsubscribe<TerritoryUnlockedEvent>(HandleUnlocked);
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(HandleProgress);
        }

        private void HandleUnlocked(TerritoryUnlockedEvent change) => RefreshEntries();
        private void HandleProgress(TerritoryProgressChangedEvent change) => RefreshEntries();

        protected override void OnRefresh()
        {
            BuildEntriesIfNeeded();
            RefreshEntries();
        }

        private void BuildEntriesIfNeeded()
        {
            if (entries.Count > 0 || content == null || entryPrefab == null)
                return;

            TerritoryDatabase database = TerritoryManager.Instance?.Database;
            if (database?.Territories == null)
                return;

            for (int i = 0; i < database.Territories.Count; i++)
            {
                TerritoryDefinition territory = database.Territories[i];
                if (territory == null)
                    continue;

                TerritorySelectionEntryUI entry = Instantiate(entryPrefab, content);
                entry.Bind(territory, TravelRequested);
                entries.Add(entry);
            }
        }

        private void RefreshEntries()
        {
            for (int i = 0; i < entries.Count; i++)
                entries[i]?.RefreshState();
        }

        private void TravelRequested(string territoryId)
        {
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null)
            {
                SetFeedback("ExpeditionRuntimeManager is unavailable.");
                return;
            }

            if (!runtime.TravelToTerritory(territoryId))
            {
                SetFeedback(runtime.LastFailureReason);
                return;
            }

            SetFeedback("Travel started...");
            CloseRequested();
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null)
                feedbackText.text = message;
        }

        private void CloseRequested()
        {
            if (ScreenManager.Instance != null && ScreenManager.Instance.CurrentScreen == this)
            {
                if (!ScreenManager.Instance.Back())
                    ScreenManager.Instance.CloseCurrentScreen();
            }
            else
            {
                Close();
            }
        }
    }
}
