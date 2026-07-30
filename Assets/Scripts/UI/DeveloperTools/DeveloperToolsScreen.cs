using System;
using System.Collections.Generic;
using IdleHeroFortress.DeveloperTools;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperToolsScreen : UIScreen
    {
        [Header("Navigation")]
        [SerializeField] private Button overviewTabButton;
        [SerializeField] private Button resourcesTabButton;
        [SerializeField] private Button territoriesTabButton;
        [SerializeField] private Button prestigeTabButton;
        [SerializeField] private Button saveTabButton;
        [SerializeField] private Button closeButton;

        [Header("Panels")]
        [SerializeField] private GameObject overviewPanel;
        [SerializeField] private GameObject resourcesPanel;
        [SerializeField] private GameObject territoriesPanel;
        [SerializeField] private GameObject prestigePanel;
        [SerializeField] private GameObject savePanel;

        [Header("Overview")]
        [SerializeField] private TMP_Text overviewRuntimeText;

        [Header("Resources")]
        [SerializeField] private Transform resourceContent;
        [SerializeField] private DeveloperResourceRowUI resourceRowPrefab;

        [Header("Territories")]
        [SerializeField] private Transform territoryContent;
        [SerializeField] private DeveloperTerritoryRowUI territoryRowPrefab;

        [Header("Prestige")]
        [SerializeField] private TMP_Text prestigeSummaryText;
        [SerializeField] private TMP_InputField prestigeAmountInput;
        [SerializeField] private Button addPrestigeButton;
        [SerializeField] private Button setPrestigeButton;

        [Header("Save")]
        [SerializeField] private Button saveNowButton;
        [SerializeField] private Button reloadButton;
        [SerializeField] private Button freshSaveButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text feedbackText;

        [Header("Confirmation")]
        [SerializeField] private GameObject confirmationOverlay;
        [SerializeField] private TMP_Text confirmationText;
        [SerializeField] private Button confirmationAcceptButton;
        [SerializeField] private Button confirmationCancelButton;

        private readonly List<DeveloperResourceRowUI> resourceRows = new();
        private readonly List<DeveloperTerritoryRowUI> territoryRows = new();
        private Action pendingConfirmedAction;

        protected override void OnInitialize()
        {
            overviewTabButton?.onClick.AddListener(() => ShowPanel(overviewPanel));
            resourcesTabButton?.onClick.AddListener(() => ShowPanel(resourcesPanel));
            territoriesTabButton?.onClick.AddListener(() => ShowPanel(territoriesPanel));
            prestigeTabButton?.onClick.AddListener(() => ShowPanel(prestigePanel));
            saveTabButton?.onClick.AddListener(() => ShowPanel(savePanel));
            closeButton?.onClick.AddListener(CloseRequested);
            addPrestigeButton?.onClick.AddListener(() => ChangePrestige(false));
            setPrestigeButton?.onClick.AddListener(() => ChangePrestige(true));
            saveNowButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.SaveNow() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            reloadButton?.onClick.AddListener(() => AskConfirmation("Reload the save from disk? Unsaved runtime changes will be lost.", () => Execute(DeveloperToolsService.Instance?.ReloadFromDisk() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable."))));
            freshSaveButton?.onClick.AddListener(() => AskConfirmation("DELETE the current local save and create a fresh one? This cannot be undone.", () => Execute(DeveloperToolsService.Instance?.CreateFreshSave() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable."))));
            confirmationAcceptButton?.onClick.AddListener(AcceptConfirmation);
            confirmationCancelButton?.onClick.AddListener(CancelConfirmation);
            if (prestigeAmountInput != null && string.IsNullOrWhiteSpace(prestigeAmountInput.text)) prestigeAmountInput.text = "10";
            if (confirmationOverlay != null) confirmationOverlay.SetActive(false);
            BuildRows();
        }

        protected override void OnOpen()
        {
            if (DeveloperToolsService.Instance == null || !DeveloperToolsService.Instance.IsAvailable)
            {
                Debug.LogWarning("[DeveloperToolsScreen] Developer Tools are unavailable in this build.", this);
                CloseRequested();
                return;
            }
            BuildRows();
            ShowPanel(overviewPanel);
        }

        protected override void OnRefresh()
        {
            RefreshAll();
        }

        private void BuildRows()
        {
            if (resourceContent != null && resourceRowPrefab != null && resourceRows.Count == 0)
            {
                foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
                {
                    DeveloperResourceRowUI row = Instantiate(resourceRowPrefab, resourceContent);
                    row.Bind(type, ResourceOperationRequested);
                    resourceRows.Add(row);
                }
            }

            if (territoryContent != null && territoryRowPrefab != null && territoryRows.Count == 0)
            {
                IReadOnlyList<TerritoryDefinition> territories = DeveloperToolsService.Instance?.GetTerritories();
                if (territories == null) return;
                for (int i = 0; i < territories.Count; i++)
                {
                    TerritoryDefinition territory = territories[i];
                    if (territory == null) continue;
                    DeveloperTerritoryRowUI row = Instantiate(territoryRowPrefab, territoryContent);
                    row.Bind(territory, TerritoryOperationRequested);
                    territoryRows.Add(row);
                }
            }
        }

        private void ShowPanel(GameObject target)
        {
            if (overviewPanel != null) overviewPanel.SetActive(target == overviewPanel);
            if (resourcesPanel != null) resourcesPanel.SetActive(target == resourcesPanel);
            if (territoriesPanel != null) territoriesPanel.SetActive(target == territoriesPanel);
            if (prestigePanel != null) prestigePanel.SetActive(target == prestigePanel);
            if (savePanel != null) savePanel.SetActive(target == savePanel);
            RefreshAll();
        }

        private void RefreshAll()
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryPrestigePreview preview = TerritoryPrestigeSystem.Instance != null ? TerritoryPrestigeSystem.Instance.GetActivePreview() : default;
            if (overviewRuntimeText != null)
            {
                string territoryName = territoryManager?.ActiveTerritory != null ? territoryManager.ActiveTerritory.DisplayName : "None";
                int wave = territoryManager?.ActiveProgress?.CurrentWave ?? 0;
                overviewRuntimeText.text = $"Build: {(Debug.isDebugBuild ? "Development" : "Release")}\nActive Territory: {territoryName}\nCurrent Wave: {wave:N0}\nTime Scale: {Time.timeScale:0.##}";
            }
            if (prestigeSummaryText != null)
                prestigeSummaryText.text = string.IsNullOrWhiteSpace(preview.TerritoryId) ? "No active Prestige context." : $"{preview.TerritoryName}\nCurrency: {preview.CurrentCurrency:N0} {preview.CurrencyName}\nPrestiges: {preview.PrestigeCount:N0}\nCycle Best: {preview.CycleBestWave:N0}";

            for (int i = 0; i < resourceRows.Count; i++) resourceRows[i]?.RefreshAmount();
            for (int i = 0; i < territoryRows.Count; i++) territoryRows[i]?.RefreshState();
        }

        private void ResourceOperationRequested(ResourceType type, int value, bool setExact)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.") : setExact ? service.SetResource(type, value) : service.AddResource(type, value));
        }

        private void TerritoryOperationRequested(string territoryId, bool activate)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.") : activate ? service.SetActiveTerritory(territoryId) : service.UnlockTerritory(territoryId));
        }

        private void ChangePrestige(bool setExact)
        {
            if (prestigeAmountInput == null || !long.TryParse(prestigeAmountInput.text, out long amount))
            {
                Execute(DeveloperToolResult.Fail("Enter a valid whole number."));
                return;
            }
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.") : setExact ? service.SetActivePrestigeCurrency(amount) : service.AddActivePrestigeCurrency(amount));
        }

        private void Execute(DeveloperToolResult result)
        {
            if (feedbackText != null) feedbackText.text = result.Message;
            RefreshAll();
        }

        private void AskConfirmation(string message, Action confirmedAction)
        {
            pendingConfirmedAction = confirmedAction;
            if (confirmationText != null) confirmationText.text = message;
            if (confirmationOverlay != null) confirmationOverlay.SetActive(true);
        }

        private void AcceptConfirmation()
        {
            Action action = pendingConfirmedAction;
            CancelConfirmation();
            action?.Invoke();
        }

        private void CancelConfirmation()
        {
            pendingConfirmedAction = null;
            if (confirmationOverlay != null) confirmationOverlay.SetActive(false);
        }

        private void CloseRequested()
        {
            CancelConfirmation();
            if (ScreenManager.Instance != null && ScreenManager.Instance.CurrentScreen == this)
            {
                if (!ScreenManager.Instance.Back()) ScreenManager.Instance.CloseCurrentScreen();
            }
            else Close();
        }
    }
}
