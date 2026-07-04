using IdleHeroFortress.UI.Framework;
using UnityEngine;

namespace IdleHeroFortress.Fortress
{
    /// <summary>
    /// Generic navigation helper for fortress buildings.
    /// Kept separate from UI buttons so future systems can open buildings by id.
    /// </summary>
    public sealed class BuildingNavigation : MonoBehaviour
    {
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private ScreenManager screenManager;

        private void Awake()
        {
            if (buildingManager == null)
                buildingManager = BuildingManager.Instance;

            if (screenManager == null)
                screenManager = ScreenManager.Instance;
        }

        public bool OpenBuilding(BuildingDefinition building)
        {
            if (building == null)
                return false;

            if (buildingManager != null)
                buildingManager.TrySelectBuilding(building);

            if (building.ComingSoon || string.IsNullOrWhiteSpace(building.TargetScreenId))
                return false;

            ScreenManager manager = screenManager != null ? screenManager : ScreenManager.Instance;
            return manager != null && manager.OpenScreen(building.TargetScreenId);
        }

        public bool OpenBuildingById(string buildingId)
        {
            BuildingManager manager = buildingManager != null ? buildingManager : BuildingManager.Instance;
            BuildingDefinition building = manager != null ? manager.GetBuildingById(buildingId) : null;
            return OpenBuilding(building);
        }
    }
}
