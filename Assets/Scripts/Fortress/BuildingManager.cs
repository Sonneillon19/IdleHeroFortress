using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Fortress
{
    /// <summary>
    /// Runtime coordinator for fortress building selection and simple unlock checks.
    ///
    /// Current scope: provide a single place for building selection intent.
    /// Future scope: building levels, unlock requirements, upgrade costs and bonuses.
    /// </summary>
    public sealed class BuildingManager : MonoBehaviour
    {
        public static BuildingManager Instance { get; private set; }

        [SerializeField] private BuildingDatabase buildingDatabase;
        [SerializeField] private int currentFortressLevel = 1;

        public BuildingDatabase BuildingDatabase => buildingDatabase;
        public int CurrentFortressLevel => currentFortressLevel;
        public BuildingDefinition SelectedBuilding { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public bool IsUnlocked(BuildingDefinition building)
        {
            if (building == null)
                return false;

            return currentFortressLevel >= building.UnlockFortressLevel;
        }

        public bool TrySelectBuilding(BuildingDefinition building)
        {
            if (building == null)
                return false;

            SelectedBuilding = building;
            EventBus.Publish(new BuildingSelectedEvent(building));
            return true;
        }

        public BuildingDefinition GetBuildingById(string buildingId)
        {
            return buildingDatabase != null ? buildingDatabase.GetById(buildingId) : null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
