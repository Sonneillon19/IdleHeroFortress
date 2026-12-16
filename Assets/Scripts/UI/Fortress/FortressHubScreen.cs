using System.Collections.Generic;
using IdleHeroFortress.Army;
using IdleHeroFortress.UI.Fortress.Barracks;
using TMPro;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Fortress;
using IdleHeroFortress.Managers;
using IdleHeroFortress.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress
{
    /// <summary>
    /// Main fortress hub screen.
    ///
    /// Data-driven rule: this screen reads BuildingDefinition assets from a
    /// BuildingDatabase. It does not hardcode Barracks, Mine, Forge, etc.
    /// </summary>
    public sealed class FortressHubScreen : UIScreen
    {
        internal const string DefaultScreenId = "FortressHubScreen";
        internal const string BarracksScreenId = "BarracksScreen";

        [Header("Buildings Source")]
        [SerializeField] private BuildingDatabase buildingDatabase;

        [Tooltip("Temporary fallback while migrating. Prefer BuildingDatabase for new setup.")]
        [SerializeField] private List<BuildingDefinition> buildings = new();

        [Header("UI")]
        [SerializeField] private Transform buildingButtonParent;
        [SerializeField] private BuildingButtonUI buildingButtonPrefab;
        [SerializeField] private BuildingPanelHostUI panelHost;

        [Header("Behavior")]
        [SerializeField] private bool rebuildOnOpen = true;
        [SerializeField] private bool clearPlaceholderOnOpen = true;

        private FirstRunTutorial tutorial;

        protected override void OnOpen()
        {
            ResizeBuildingGrid();

            if (clearPlaceholderOnOpen && panelHost != null)
                panelHost.HideAll();

            if (rebuildOnOpen)
                BuildBuildingButtons();

            if (tutorial == null && ScreenManager.Instance?.IsScreenRegistered(BarracksScreenId) == true)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    tutorial = new FirstRunTutorial(this, canvas.rootCanvas, BarracksScreenId);
                }
            }
        }

        protected override void OnClose()
        {
            if (panelHost != null)
                panelHost.HideAll();
        }

        protected override void OnRefresh()
        {
            // Reserved for future updates such as building unlock status, levels,
            // notifications, upgrade availability, etc.
        }

        private void OnRectTransformDimensionsChange()
        {
            if (IsOpen)
                ResizeBuildingGrid();
        }

        private void ResizeBuildingGrid()
        {
            if (buildingButtonParent is not RectTransform rect ||
                !rect.TryGetComponent(out GridLayoutGroup grid) ||
                grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount)
                return;

            int columns = Mathf.Max(1, grid.constraintCount);
            float width = rect.rect.width - grid.padding.horizontal - grid.spacing.x * (columns - 1);
            if (width > 0)
                grid.cellSize = new Vector2(Mathf.Floor(width / columns), grid.cellSize.y);
        }

        public void BuildBuildingButtons()
        {
            if (buildingButtonParent == null || buildingButtonPrefab == null)
            {
                Debug.LogWarning("[FortressHubScreen] Missing button parent or button prefab.");
                return;
            }

            ClearButtons();

            List<BuildingDefinition> orderedBuildings = GetOrderedBuildings();

            foreach (BuildingDefinition building in orderedBuildings)
            {
                if (!CanOpenBuilding(building))
                    continue;

                BuildingButtonUI button = Instantiate(buildingButtonPrefab, buildingButtonParent);
                button.Initialize(building, HandleBuildingClicked);
            }
        }

        private List<BuildingDefinition> GetOrderedBuildings()
        {
            if (buildingDatabase != null)
                return buildingDatabase.GetOrderedBuildings();

            List<BuildingDefinition> orderedBuildings = new(buildings);
            orderedBuildings.RemoveAll(building => building == null);
            orderedBuildings.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
            return orderedBuildings;
        }

        private void HandleBuildingClicked(BuildingDefinition building)
        {
            if (building == null)
                return;

            EventBus.Publish(new BuildingSelectedEvent(building));

            if (CanOpenBuilding(building))
            {
                ScreenManager.Instance.OpenScreen(building.TargetScreenId);
                return;
            }

            if (panelHost != null)
                panelHost.ShowPlaceholder(building);
        }

        private static bool CanOpenBuilding(BuildingDefinition building)
        {
            ScreenManager screenManager = ScreenManager.Instance;
            return building != null &&
                   !building.ComingSoon &&
                   screenManager != null &&
                   screenManager.IsScreenRegistered(building.TargetScreenId);
        }

        private void OnDestroy() => tutorial?.Dispose();

        private void ClearButtons()
        {
            for (int i = buildingButtonParent.childCount - 1; i >= 0; i--)
            {
                Destroy(buildingButtonParent.GetChild(i).gameObject);
            }
        }
    }

    internal sealed class FirstRunTutorial
    {
        private readonly FortressHubScreen fortress;
        private readonly string barracksScreenId;
        private readonly GameObject panel;
        private readonly TMP_Text instruction;
        private readonly TMP_Text actionLabel;
        private bool showSaveError;

        public FirstRunTutorial(FortressHubScreen hub, Canvas canvas, string barracksScreenId)
        {
            fortress = hub;
            this.barracksScreenId = barracksScreenId;
            var background = CreateImage("Guía de primera partida", canvas.transform, new Color32(28, 49, 65, 255));
            panel = background.gameObject;
            Canvas guideCanvas = panel.AddComponent<Canvas>();
            guideCanvas.overrideSorting = true;
            guideCanvas.sortingOrder = canvas.sortingOrder + 10;
            panel.AddComponent<GraphicRaycaster>();
            background.raycastTarget = false;
            Place(background.rectTransform, new Vector2(.035f, .61f), new Vector2(.965f, .73f));

            instruction = CreateLabel(background.transform, new Color32(255, 240, 212, 255),
                new Vector2(.035f, .08f), new Vector2(.64f, .92f));

            Image actionImage = CreateImage("Acción", background.transform, new Color32(255, 197, 94, 255));
            Place(actionImage.rectTransform, new Vector2(.67f, .18f), new Vector2(.97f, .82f));
            Button action = actionImage.gameObject.AddComponent<Button>();
            action.targetGraphic = actionImage;
            action.onClick.AddListener(Advance);
            actionLabel = CreateLabel(actionImage.transform, new Color32(45, 35, 24, 255),
                new Vector2(.04f, .04f), new Vector2(.96f, .96f));
            Canvas.preWillRenderCanvases += Refresh;
            Refresh();
        }

        public void Dispose()
        {
            Canvas.preWillRenderCanvases -= Refresh;
            if (panel != null)
                Object.Destroy(panel);
        }

        private void Refresh()
        {
            if (panel == null)
                return;

            UIScreen current = ScreenManager.Instance?.CurrentScreen;
            var barracks = current as BarracksScreen;
            bool visible = SaveManager.Instance?.CurrentSave?.FirstRunTutorialPending == true &&
                (current == fortress || barracks != null);
            panel.SetActive(visible);
            if (!visible)
            {
                showSaveError = false;
                return;
            }

            if (current == fortress)
            {
                instruction.text = "Abre Cuartel para preparar a tus héroes para la expedición.";
                actionLabel.text = "Ir a Cuartel";
            }
            else if (barracks.ShowingArmy && HasHeroes())
            {
                instruction.text = showSaveError
                    ? "No se pudo guardar la guía. Intenta volver al combate de nuevo."
                    : "Revisa tu formación en Ejército. Puedes volver a Héroes para cambiarla.";
                actionLabel.text = "Volver al combate";
            }
            else if (barracks.ShowingArmy)
            {
                instruction.text = "Tu formación está vacía. Añade al menos un héroe para continuar.";
                actionLabel.text = "Ver Héroes";
            }
            else
            {
                instruction.text = "Toca Add junto a un héroe para añadirlo. Remove lo retira.";
                actionLabel.text = "Ver Ejército";
            }
        }

        private void Advance()
        {
            ScreenManager screens = ScreenManager.Instance;
            if (screens.CurrentScreen == fortress)
            {
                screens.OpenScreen(barracksScreenId, false);
                return;
            }

            if (screens.CurrentScreen is not BarracksScreen barracks)
                return;

            if (!barracks.ShowingArmy)
            {
                barracks.ShowArmyTab();
                return;
            }

            if (!HasHeroes())
            {
                barracks.ShowHeroesTab();
                return;
            }

            SaveManager manager = SaveManager.Instance;
            var save = manager.CurrentSave;
            save.FirstRunTutorialPending = false;
            showSaveError = !manager.TrySave();
            if (showSaveError)
            {
                save.FirstRunTutorialPending = true;
                return;
            }

            screens.OpenScreen(fortress.ScreenId, false);
        }

        private static bool HasHeroes() => (ArmyManager.Instance?.GetSelectedHeroIds().Count ?? 0) > 0;

        private static Image CreateImage(string objectName, Transform parent, Color color)
        {
            var image = new GameObject(objectName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static TMP_Text CreateLabel(Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            Place(label.rectTransform, min, max);
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 32;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
