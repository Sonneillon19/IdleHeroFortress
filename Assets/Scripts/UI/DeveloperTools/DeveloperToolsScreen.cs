using System;
using System.Collections.Generic;
using System.Globalization;
using IdleHeroFortress.DeveloperTools;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Save;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperToolsScreen : UIScreen
    {
        public const string Id = "developer_tools";

        [Header("Navigation")]
        [SerializeField] private Button overviewTabButton;
        [SerializeField] private Button resourcesTabButton;
        [SerializeField] private Button heroesTabButton;
        [SerializeField] private Button equipmentTabButton;
        [SerializeField] private Button enemiesTabButton;
        [SerializeField] private Button runtimeTabButton;
        [SerializeField] private Button lootTabButton;
        [SerializeField] private Button forgeTabButton;
        [SerializeField] private Button missionsTabButton;
        [SerializeField] private Button territoriesTabButton;
        [SerializeField] private Button prestigeTabButton;
        [SerializeField] private Button saveTabButton;
        [SerializeField] private Button closeButton;

        [Header("Panels")]
        [SerializeField] private GameObject overviewPanel;
        [SerializeField] private GameObject resourcesPanel;
        [SerializeField] private GameObject heroesPanel;
        [SerializeField] private GameObject equipmentPanel;
        [SerializeField] private GameObject enemiesPanel;
        [SerializeField] private GameObject runtimePanel;
        [SerializeField] private GameObject lootPanel;
        [SerializeField] private GameObject forgePanel;
        [SerializeField] private GameObject missionsPanel;
        [SerializeField] private GameObject territoriesPanel;
        [SerializeField] private GameObject prestigePanel;
        [SerializeField] private GameObject savePanel;

        [Header("Overview")]
        [SerializeField] private TMP_Text overviewRuntimeText;

        [Header("Resources")]
        [SerializeField] private Transform resourceContent;
        [SerializeField] private DeveloperResourceRowUI resourceRowPrefab;

        [Header("Heroes")]
        [SerializeField] private Transform heroContent;
        [SerializeField] private DeveloperHeroRowUI heroRowPrefab;

        [Header("Equipment")]
        [SerializeField] private Transform equipmentContent;
        [SerializeField] private DeveloperEquipmentRowUI equipmentRowPrefab;

        [Header("Hero Runtime Actions")]
        [SerializeField] private Button healAllHeroesButton;
        [SerializeField] private Button killAllHeroesButton;

        [Header("Enemies")]
        [SerializeField] private Transform enemyContent;
        [SerializeField] private DeveloperEnemyRowUI enemyRowPrefab;
        [SerializeField] private Button clearEnemySandboxButton;
        [SerializeField] private Button resumeExpeditionButton;
        [SerializeField] private TMP_Text enemySandboxSummaryText;

        [Header("Runtime Inspector")]
        [SerializeField] private TMP_Text runtimeInspectorText;
        [SerializeField] private Button refreshRuntimeButton;
        private bool showingBalance;
        private float nextBalanceRefresh;

        [Header("Loot Runtime Tools")]
        [SerializeField] private Transform lootContent;
        [SerializeField] private DeveloperLootRowUI lootRowPrefab;
        [SerializeField] private Button presentMaterialButton;
        [SerializeField] private Button presentRareEquipmentButton;
        [SerializeField] private Button skipLootPresentationButton;

        [Header("Forge Runtime Tools")]
        [SerializeField] private Transform forgeItemContent;
        [SerializeField] private DeveloperForgeItemRowUI forgeItemRowPrefab;
        [SerializeField] private Transform forgeRecipeContent;
        [SerializeField] private DeveloperForgeRecipeRowUI forgeRecipeRowPrefab;
        [SerializeField] private TMP_InputField forgeGoldInput;
        [SerializeField] private TMP_InputField forgeDustInput;
        [SerializeField] private Button addForgeResourcesButton;

        [Header("Mission Runtime Tools")]
        [SerializeField] private Transform missionContent;
        [SerializeField] private DeveloperMissionRowUI missionRowPrefab;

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
        private readonly List<DeveloperHeroRowUI> heroRows = new();
        private readonly List<DeveloperEquipmentRowUI> equipmentRows = new();
        private readonly List<DeveloperEnemyRowUI> enemyRows = new();
        private readonly List<DeveloperTerritoryRowUI> territoryRows = new();
        private readonly List<DeveloperLootRowUI> lootRows = new();
        private readonly List<DeveloperForgeItemRowUI> forgeItemRows = new();
        private readonly List<DeveloperForgeRecipeRowUI> forgeRecipeRows = new();
        private readonly List<DeveloperMissionRowUI> missionRows = new();
        private Action pendingConfirmedAction;
        private TMP_InputField quickExpeditionHoursInput;
        private TMP_InputField waveInput;

        protected override void OnInitialize()
        {
            if (feedbackText != null) feedbackText.text = string.Empty;
            overviewTabButton?.onClick.AddListener(() => ShowPanel(overviewPanel));
            resourcesTabButton?.onClick.AddListener(() => ShowPanel(resourcesPanel));
            heroesTabButton?.onClick.AddListener(() => ShowPanel(heroesPanel));
            equipmentTabButton?.onClick.AddListener(() => ShowPanel(equipmentPanel));
            enemiesTabButton?.onClick.AddListener(() => ShowPanel(enemiesPanel));
            runtimeTabButton?.onClick.AddListener(() => ShowPanel(runtimePanel));
            lootTabButton?.onClick.AddListener(() => ShowPanel(lootPanel));
            forgeTabButton?.onClick.AddListener(() => ShowPanel(forgePanel));
            missionsTabButton?.onClick.AddListener(() => ShowPanel(missionsPanel));
            territoriesTabButton?.onClick.AddListener(() => ShowPanel(territoriesPanel));
            prestigeTabButton?.onClick.AddListener(() => ShowPanel(prestigePanel));
            saveTabButton?.onClick.AddListener(() => ShowPanel(savePanel));
            closeButton?.onClick.AddListener(CloseRequested);
            healAllHeroesButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.HealAllHeroes() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            killAllHeroesButton?.onClick.AddListener(() => AskConfirmation("Defeat every active hero?", () => Execute(DeveloperToolsService.Instance?.KillAllHeroes() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable."))));
            clearEnemySandboxButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.ClearEnemySandbox() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            resumeExpeditionButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.ResumeExpeditionAfterSandbox() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            refreshRuntimeButton?.onClick.AddListener(RefreshAll);
            CreateRuntimeControls();
            presentMaterialButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.PresentDebugLoot(LootType.Material) ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            presentRareEquipmentButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.PresentDebugEquipment(IdleHeroFortress.Equipment.EquipmentRarity.Rare) ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            skipLootPresentationButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.SkipAllLootPresentation() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            addForgeResourcesButton?.onClick.AddListener(AddForgeResources);
            addPrestigeButton?.onClick.AddListener(() => ChangePrestige(false));
            setPrestigeButton?.onClick.AddListener(() => ChangePrestige(true));
            saveNowButton?.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.SaveNow() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")));
            reloadButton?.onClick.AddListener(() => AskConfirmation("Reload the save from disk? Unsaved runtime changes will be lost.", () => Execute(DeveloperToolsService.Instance?.ReloadFromDisk() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable."))));
            freshSaveButton?.onClick.AddListener(() => AskConfirmation("DELETE the current local save and create a fresh one? This cannot be undone.", () => Execute(DeveloperToolsService.Instance?.CreateFreshSave() ?? DeveloperToolResult.Fail("DeveloperToolsService is unavailable."))));
            AddReplayTutorialButton();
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

        protected override void OnClose() => CancelConfirmation();

        private void Update()
        {
            if (showingBalance && runtimePanel.activeInHierarchy && Time.unscaledTime >= nextBalanceRefresh)
                ShowBalance();
        }

        private void ShowBalance()
        {
            showingBalance = true;
            nextBalanceRefresh = Time.unscaledTime + 1f;
            runtimeInspectorText.text = DeveloperToolsService.Instance?.GetBalanceSummary() ?? "Dev Tools no disponible.";
        }

        private void CreateRuntimeControls()
        {
            if (runtimePanel == null || runtimeInspectorText == null || refreshRuntimeButton == null ||
                prestigeAmountInput == null)
                return;

            runtimeInspectorText.enableAutoSizing = true;
            runtimeInspectorText.fontSizeMin = 18;
            runtimeInspectorText.fontSizeMax = 26;
            runtimeInspectorText.overflowMode = TextOverflowModes.Truncate;
            quickExpeditionHoursInput = CreateRuntimeRow("Horas a simular", "Simular exploración", 132f,
                DeveloperToolsService.DefaultQuickExpeditionHours.ToString(CultureInfo.InvariantCulture),
                false, ShowQuickExpeditionPreview);
            waveInput = CreateRuntimeRow("Oleada", "Saltar a oleada", 206f, "1000", true, RequestWaveJump);

            var balance = RuntimeButton("Balance Renacer", ShowBalance);
            PlaceRuntimeControl((RectTransform)balance.transform, 0, 1, 24, -24, 280);
            var details = runtimeInspectorText.rectTransform;
            details.offsetMax = new Vector2(details.offsetMax.x, -328);
        }

        private TMP_InputField CreateRuntimeRow(string caption, string action, float y, string initial,
            bool integer, UnityEngine.Events.UnityAction callback)
        {
            var label = Instantiate(runtimeInspectorText, runtimePanel.transform);
            label.name = caption;
            label.text = caption;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceRuntimeControl(label.rectTransform, 0, .28f, 24, -6, y);

            var input = Instantiate(prestigeAmountInput, runtimePanel.transform);
            input.name = integer ? "WaveInput" : "QuickExpeditionHours";
            input.contentType = integer ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.Standard;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.keyboardType = integer ? TouchScreenKeyboardType.NumberPad : TouchScreenKeyboardType.DecimalPad;
            input.characterLimit = 10;
            var viewport = input.textViewport;
            foreach (Transform child in input.transform)
                if (child != viewport) child.gameObject.SetActive(false);
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(8, 2);
            viewport.offsetMax = new Vector2(-8, -2);
            input.textComponent.enableAutoSizing = true;
            input.textComponent.fontSizeMin = 18;
            input.textComponent.fontSizeMax = 30;
            input.textComponent.alignment = TextAlignmentOptions.Center;
            input.SetTextWithoutNotify(initial);
            if (input.placeholder is TMP_Text placeholder) placeholder.text = initial;
            PlaceRuntimeControl((RectTransform)input.transform, .28f, .54f, 0, -8, y);

            var button = RuntimeButton(action, callback);
            PlaceRuntimeControl((RectTransform)button.transform, .54f, 1, 4, -24, y);
            return input;
        }

        private Button RuntimeButton(string caption, UnityEngine.Events.UnityAction callback)
        {
            var button = Instantiate(refreshRuntimeButton, runtimePanel.transform);
            button.name = caption;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(callback);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = caption;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 27;
            return button;
        }

        private static void PlaceRuntimeControl(RectTransform rect, float left, float right, float insetLeft,
            float insetRight, float y)
        {
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(insetLeft, -y - 32);
            rect.offsetMax = new Vector2(insetRight, -y + 32);
        }

        private void RequestWaveJump()
        {
            showingBalance = false;
            if (!int.TryParse(waveInput.text, out int wave) || wave < 1 || wave == int.MaxValue)
            {
                runtimeInspectorText.text = "Escribe un número entero de oleada a partir de 1.";
                return;
            }

            string territory = TerritoryManager.Instance?.ActiveTerritory?.DisplayName;
            AskConfirmation($"¿Saltar a la oleada {wave:N0} de {territory}?\nSe guardará el avance y puede cambiar tu récord.", () =>
            {
                var result = DeveloperToolsService.Instance?.JumpToWave(wave)
                    ?? DeveloperToolResult.Fail("Dev Tools no está disponible.");
                Execute(result);
                runtimeInspectorText.text = result.Message + "\n\n" + runtimeInspectorText.text;
            });
        }

        private void ShowQuickExpeditionPreview()
        {
            showingBalance = false;
            string input = quickExpeditionHoursInput.text.Trim();
            if (!float.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out float hours) &&
                !float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out hours))
            {
                runtimeInspectorText.text = "Introduce una duración válida en horas.";
                return;
            }

            DeveloperToolResult result = DeveloperToolsService.Instance?.PreviewQuickExpedition(hours)
                ?? DeveloperToolResult.Fail("Dev Tools no está disponible.");
            runtimeInspectorText.text = result.Message;
        }

        private void AddReplayTutorialButton()
        {
            if (freshSaveButton == null || reloadButton == null)
                return;

            Button replay = Instantiate(reloadButton, freshSaveButton.transform.parent);
            replay.name = "ReplayFirstRunTutorialButton";
            var rect = (RectTransform)replay.transform;
            var freshRect = (RectTransform)freshSaveButton.transform;
            rect.anchoredPosition = freshRect.anchoredPosition - new Vector2(0f, freshRect.rect.height + 6f);
            TMP_Text label = replay.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = "Repetir tutorial";
            replay.onClick = new Button.ButtonClickedEvent();
            replay.onClick.AddListener(() => Execute(DeveloperToolsService.Instance?.ReplayFirstRunTutorial()
                ?? DeveloperToolResult.Fail("Dev Tools no está disponible.")));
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

            if (heroContent != null && heroRowPrefab != null && heroRows.Count == 0)
            {
                IReadOnlyList<IdleHeroFortress.Characters.HeroDefinition> heroes = DeveloperToolsService.Instance?.GetHeroes();
                if (heroes != null)
                {
                    for (int i = 0; i < heroes.Count; i++)
                    {
                        IdleHeroFortress.Characters.HeroDefinition hero = heroes[i];
                        if (hero == null) continue;
                        DeveloperHeroRowUI row = Instantiate(heroRowPrefab, heroContent);
                        row.Bind(hero, HeroOperationRequested);
                        heroRows.Add(row);
                    }
                }
            }

            if (equipmentContent != null && equipmentRowPrefab != null && equipmentRows.Count == 0)
            {
                IReadOnlyList<IdleHeroFortress.Equipment.EquipmentDefinition> definitions = DeveloperToolsService.Instance?.GetEquipmentDefinitions();
                if (definitions != null)
                {
                    for (int i = 0; i < definitions.Count; i++)
                    {
                        IdleHeroFortress.Equipment.EquipmentDefinition definition = definitions[i];
                        if (definition == null) continue;
                        DeveloperEquipmentRowUI row = Instantiate(equipmentRowPrefab, equipmentContent);
                        row.Bind(definition, EquipmentGenerationRequested);
                        equipmentRows.Add(row);
                    }
                }
            }

            if (enemyContent != null && enemyRowPrefab != null && enemyRows.Count == 0)
            {
                IReadOnlyList<EnemyDefinition> enemies = DeveloperToolsService.Instance?.GetEnemies();
                if (enemies != null)
                {
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        EnemyDefinition definition = enemies[i];
                        if (definition == null) continue;
                        DeveloperEnemyRowUI row = Instantiate(enemyRowPrefab, enemyContent);
                        row.Bind(definition, EnemySpawnRequested, EnemyValidationRequested);
                        enemyRows.Add(row);
                    }
                }
            }

            if (lootContent != null && lootRowPrefab != null && lootRows.Count == 0)
            {
                IReadOnlyList<LootTable> tables = DeveloperToolsService.Instance?.GetLootTables();
                if (tables != null)
                {
                    for (int i = 0; i < tables.Count; i++)
                    {
                        LootTable table = tables[i];
                        if (table == null) continue;
                        DeveloperLootRowUI row = Instantiate(lootRowPrefab, lootContent);
                        row.Bind(table, LootOperationRequested);
                        lootRows.Add(row);
                    }
                }
            }

            RebuildForgeRowsIfNeeded();

            if (missionContent != null && missionRowPrefab != null && missionRows.Count == 0)
            {
                IReadOnlyList<MissionDefinition> missions = DeveloperToolsService.Instance?.GetMissions();
                if (missions != null)
                {
                    for (int i = 0; i < missions.Count; i++)
                    {
                        MissionDefinition mission = missions[i];
                        if (mission == null) continue;
                        DeveloperMissionRowUI row = Instantiate(missionRowPrefab, missionContent);
                        row.Bind(mission, MissionOperationRequested);
                        missionRows.Add(row);
                    }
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
            showingBalance = false;
            SetPanelActive(overviewPanel, overviewTabButton, target);
            SetPanelActive(resourcesPanel, resourcesTabButton, target);
            SetPanelActive(heroesPanel, heroesTabButton, target);
            SetPanelActive(equipmentPanel, equipmentTabButton, target);
            SetPanelActive(enemiesPanel, enemiesTabButton, target);
            SetPanelActive(runtimePanel, runtimeTabButton, target);
            SetPanelActive(lootPanel, lootTabButton, target);
            SetPanelActive(forgePanel, forgeTabButton, target);
            SetPanelActive(missionsPanel, missionsTabButton, target);
            SetPanelActive(territoriesPanel, territoriesTabButton, target);
            SetPanelActive(prestigePanel, prestigeTabButton, target);
            SetPanelActive(savePanel, saveTabButton, target);
            RefreshAll();
        }

        private static void SetPanelActive(GameObject panel, Button tabButton, GameObject target)
        {
            bool active = panel != null && panel == target;
            if (panel != null)
                panel.SetActive(active);

            if (tabButton == null)
                return;

            if (tabButton.image != null)
                tabButton.image.color = active ? new Color32(255, 197, 94, 255) : new Color32(72, 103, 126, 255);

            TMP_Text label = tabButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = active ? new Color32(45, 35, 24, 255) : new Color32(255, 240, 212, 255);
        }


        private void RefreshAll()
        {
            showingBalance = false;
            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryPrestigePreview preview = TerritoryPrestigeSystem.Instance != null ? TerritoryPrestigeSystem.Instance.GetActivePreview() : default;
            if (overviewRuntimeText != null)
            {
                string territoryName = territoryManager?.ActiveTerritory != null ? territoryManager.ActiveTerritory.DisplayName : "None";
                int wave = territoryManager?.ActiveProgress?.CurrentWave ?? 0;
                overviewRuntimeText.text = $"Build: {(Debug.isDebugBuild ? "Development" : "Release")}\nActive Territory: {territoryName}\nCurrent Wave: {wave:N0}\nTime Scale: {Time.timeScale:0.##}";
            }
            if (runtimeInspectorText != null)
                runtimeInspectorText.text = DeveloperToolsService.Instance != null
                    ? DeveloperToolsService.Instance.GetRuntimeSummary()
                    : "DeveloperToolsService is unavailable.";

            if (enemySandboxSummaryText != null)
                enemySandboxSummaryText.text = DeveloperToolsService.Instance != null
                    ? DeveloperToolsService.Instance.GetRuntimeSummary()
                    : "Runtime unavailable.";

            if (prestigeSummaryText != null)
                prestigeSummaryText.text = string.IsNullOrWhiteSpace(preview.TerritoryId) ? "No active Prestige context." : $"{preview.TerritoryName}\nCurrency: {preview.CurrentCurrency:N0} {preview.CurrencyName}\nPrestiges: {preview.PrestigeCount:N0}\nCycle Best: {preview.CycleBestWave:N0}";

            for (int i = 0; i < resourceRows.Count; i++) resourceRows[i]?.RefreshAmount();
            for (int i = 0; i < heroRows.Count; i++) heroRows[i]?.RefreshState();
            for (int i = 0; i < enemyRows.Count; i++) enemyRows[i]?.RefreshState();
            for (int i = 0; i < territoryRows.Count; i++) territoryRows[i]?.RefreshState();
            for (int i = 0; i < forgeItemRows.Count; i++) forgeItemRows[i]?.RefreshState();
            for (int i = 0; i < missionRows.Count; i++) missionRows[i]?.RefreshState();
        }

        private void LootOperationRequested(LootTable table, int rolls, int? seed, bool grant)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null
                ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")
                : service.RunLootTable(table, rolls, seed, grant));
        }

        private void ForgeItemOperationRequested(string instanceId, ForgeDeveloperOperation operation, int affixIndex)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            if (service == null) { Execute(DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")); return; }
            DeveloperToolResult result = operation switch
            {
                ForgeDeveloperOperation.Upgrade => service.ForgeUpgrade(instanceId),
                ForgeDeveloperOperation.Refine => service.ForgeRefine(instanceId, affixIndex),
                ForgeDeveloperOperation.Salvage => service.ForgeSalvage(instanceId),
                _ => DeveloperToolResult.Fail("Unknown Forge operation.")
            };
            Execute(result);
            RebuildForgeRows(force: true);
        }

        private void ForgeCraftRequested(string recipeId)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.") : service.ForgeCraft(recipeId));
            RebuildForgeRows(force: true);
        }

        private void AddForgeResources()
        {
            long gold = 0;
            int dust = 0;
            string goldText = forgeGoldInput?.text;
            string dustText = forgeDustInput?.text;
            if ((!string.IsNullOrWhiteSpace(goldText) && (!long.TryParse(goldText, out gold) || gold < 0)) ||
                (!string.IsNullOrWhiteSpace(dustText) && (!int.TryParse(dustText, out dust) || dust < 0)) ||
                (gold == 0 && dust == 0))
            {
                Execute(DeveloperToolResult.Fail("Enter a positive whole amount of Gold or Forge Dust."));
                return;
            }

            DeveloperToolsService service = DeveloperToolsService.Instance;
            if (service == null)
            {
                Execute(DeveloperToolResult.Fail("DeveloperToolsService is unavailable."));
                return;
            }

            if (gold == 0 || dust == 0)
            {
                Execute(gold > 0 ? service.AddResource(ResourceType.Gold, gold) : service.AddResource(ResourceType.ForgeDust, dust));
                return;
            }

            DeveloperToolResult goldResult = service.AddResource(ResourceType.Gold, gold);
            if (!goldResult.Success)
            {
                Execute(goldResult);
                return;
            }

            DeveloperToolResult dustResult = service.AddResource(ResourceType.ForgeDust, dust);
            string message = $"{goldResult.Message} {dustResult.Message}";
            Execute(dustResult.Success ? DeveloperToolResult.Ok(message) : DeveloperToolResult.Fail(message));
        }

        private void MissionOperationRequested(string missionId, MissionDeveloperOperation operation)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            if (service == null) { Execute(DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")); return; }
            DeveloperToolResult result = operation switch
            {
                MissionDeveloperOperation.Complete => service.CompleteMission(missionId),
                MissionDeveloperOperation.Claim => service.ClaimMission(missionId),
                MissionDeveloperOperation.Reset => service.ResetMission(missionId),
                _ => DeveloperToolResult.Fail("Unknown mission operation.")
            };
            Execute(result);
        }

        private void RebuildForgeRowsIfNeeded() => RebuildForgeRows(false);

        private void RebuildForgeRows(bool force)
        {
            if (force)
            {
                for (int i = forgeItemRows.Count - 1; i >= 0; i--) if (forgeItemRows[i] != null) Destroy(forgeItemRows[i].gameObject);
                forgeItemRows.Clear();
                for (int i = forgeRecipeRows.Count - 1; i >= 0; i--) if (forgeRecipeRows[i] != null) Destroy(forgeRecipeRows[i].gameObject);
                forgeRecipeRows.Clear();
            }

            if (forgeItemContent != null && forgeItemRowPrefab != null && forgeItemRows.Count == 0)
            {
                IReadOnlyList<EquipmentInstanceData> items = DeveloperToolsService.Instance?.GetForgeInventory();
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        EquipmentInstanceData item = items[i];
                        if (item == null) continue;
                        DeveloperForgeItemRowUI row = Instantiate(forgeItemRowPrefab, forgeItemContent);
                        row.Bind(item, ForgeItemOperationRequested);
                        forgeItemRows.Add(row);
                    }
                }
            }

            if (forgeRecipeContent != null && forgeRecipeRowPrefab != null && forgeRecipeRows.Count == 0)
            {
                IReadOnlyList<ForgeRecipeDefinition> recipes = DeveloperToolsService.Instance?.GetForgeRecipes();
                if (recipes != null)
                {
                    for (int i = 0; i < recipes.Count; i++)
                    {
                        ForgeRecipeDefinition recipe = recipes[i];
                        if (recipe == null) continue;
                        DeveloperForgeRecipeRowUI row = Instantiate(forgeRecipeRowPrefab, forgeRecipeContent);
                        row.Bind(recipe, ForgeCraftRequested);
                        forgeRecipeRows.Add(row);
                    }
                }
            }
        }

        private void ResourceOperationRequested(ResourceType type, long value, bool setExact)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.") : setExact ? service.SetResource(type, value) : service.AddResource(type, value));
        }


        private void HeroOperationRequested(string heroId, int value, HeroDeveloperOperation operation)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            if (service == null) { Execute(DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")); return; }
            DeveloperToolResult result = operation switch
            {
                HeroDeveloperOperation.Unlock => service.UnlockHero(heroId),
                HeroDeveloperOperation.AddLevels => service.AddHeroLevels(heroId, value),
                HeroDeveloperOperation.SetLevel => service.SetHeroLevel(heroId, value),
                HeroDeveloperOperation.Spawn => service.SpawnHero(heroId),
                _ => DeveloperToolResult.Fail("Unknown hero operation.")
            };
            Execute(result);
        }

        private void EnemySpawnRequested(string enemyId, EncounterType type, int wave, int quantity)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null
                ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")
                : service.SpawnEnemySandbox(enemyId, type, wave, quantity));
        }

        private void EnemyValidationRequested(EnemyDefinition definition, TMP_Text targetText)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            string result = service != null ? service.ValidateEnemy(definition) : "DeveloperToolsService unavailable";
            if (targetText != null) targetText.text = result == "VALID" ? "Valid" : "See feedback";
            Execute(result == "VALID"
                ? DeveloperToolResult.Ok($"{definition.DisplayName}: VALID")
                : DeveloperToolResult.Fail($"{definition.DisplayName}: {result}"));
        }

        private void EquipmentGenerationRequested(string equipmentId, IdleHeroFortress.Equipment.EquipmentRarity rarity, int level, int? seed)
        {
            DeveloperToolsService service = DeveloperToolsService.Instance;
            Execute(service == null
                ? DeveloperToolResult.Fail("DeveloperToolsService is unavailable.")
                : service.GenerateEquipment(equipmentId, rarity, level, seed));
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
