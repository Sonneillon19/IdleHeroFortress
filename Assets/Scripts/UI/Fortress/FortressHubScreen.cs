using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Fortress;
using IdleHeroFortress.UI.Framework;
using UnityEngine;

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

        protected override void OnOpen()
        {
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
                if (building == null)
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

            bool canOpenScreen =
                !building.ComingSoon &&
                !string.IsNullOrWhiteSpace(building.TargetScreenId) &&
                ScreenManager.Instance != null &&
                ScreenManager.Instance.IsScreenRegistered(building.TargetScreenId);

            if (canOpenScreen)
            {
                ScreenManager.Instance.OpenScreen(building.TargetScreenId);
                return;
            }

            if (panelHost != null)
                panelHost.ShowPlaceholder(building);
        }

        private void ClearButtons()
        {
            for (int i = buildingButtonParent.childCount - 1; i >= 0; i--)
            {
                Destroy(buildingButtonParent.GetChild(i).gameObject);
            }
        }
    }
}
