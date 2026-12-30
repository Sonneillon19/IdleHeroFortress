using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Fortress;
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
        [SerializeField] private BottomNavigationUI bottomNavigation;

        [Header("Behavior")]
        [SerializeField] private bool rebuildOnOpen = true;
        [SerializeField] private bool clearPlaceholderOnOpen = true;

        private FirstRunTutorial tutorial;

        protected override void OnInitialize()
        {
            Canvas canvas = GetComponentInParent<Canvas>(true);
            if (canvas != null)
                tutorial = new FirstRunTutorial(canvas.rootCanvas, bottomNavigation);
        }

        protected override void OnOpen()
        {
            ResizeBuildingGrid();

            if (clearPlaceholderOnOpen && panelHost != null)
                panelHost.HideAll();

            if (rebuildOnOpen)
                BuildBuildingButtons();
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
                if (!CanOpenBuilding(building) || building.TargetScreenId == BarracksScreenId ||
                    bottomNavigation?.HasShortcut(building.TargetScreenId) == true)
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
}
