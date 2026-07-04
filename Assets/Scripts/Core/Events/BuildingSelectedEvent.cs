using IdleHeroFortress.Fortress;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct BuildingSelectedEvent
    {
        public readonly BuildingDefinition Building;
        public readonly string BuildingId;

        public BuildingSelectedEvent(BuildingDefinition building)
        {
            Building = building;
            BuildingId = building != null ? building.BuildingId : string.Empty;
        }
    }
}
