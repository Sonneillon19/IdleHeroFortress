using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Fortress
{
    /// <summary>
    /// Data-driven registry for fortress buildings.
    ///
    /// The Fortress Hub reads this asset instead of hardcoding buildings in code.
    /// Adding a new building should be mostly data work: create a BuildingDefinition
    /// and add it to this database.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BuildingDatabase",
        menuName = "Idle Hero Fortress/Fortress/Building Database"
    )]
    public sealed class BuildingDatabase : ScriptableObject
    {
        [SerializeField] private List<BuildingDefinition> buildings = new();

        public IReadOnlyList<BuildingDefinition> Buildings => buildings;

        public List<BuildingDefinition> GetOrderedBuildings()
        {
            List<BuildingDefinition> ordered = new(buildings);
            ordered.RemoveAll(building => building == null);
            ordered.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
            return ordered;
        }

        public BuildingDefinition GetById(string buildingId)
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            foreach (BuildingDefinition building in buildings)
            {
                if (building == null)
                    continue;

                if (building.BuildingId == buildingId)
                    return building;
            }

            return null;
        }
    }
}
