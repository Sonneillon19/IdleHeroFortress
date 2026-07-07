using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Economy.Production
{
    [CreateAssetMenu(
        fileName = "ProductionBuildingDatabase",
        menuName = "Idle Hero Fortress/Economy/Production Building Database"
    )]
    public sealed class ProductionBuildingDatabase : ScriptableObject
    {
        [SerializeField] private List<ProductionBuildingDefinition> buildings = new();

        public IReadOnlyList<ProductionBuildingDefinition> Buildings => buildings;

        public ProductionBuildingDefinition GetById(string buildingId)
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            foreach (ProductionBuildingDefinition building in buildings)
            {
                if (building != null && building.BuildingId == buildingId)
                    return building;
            }

            return null;
        }
    }
}
