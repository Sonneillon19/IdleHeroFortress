using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Economy.Production
{
    [CreateAssetMenu(
        fileName = "ProductionBuildingDefinition",
        menuName = "Idle Hero Fortress/Economy/Production Building Definition"
    )]
    public sealed class ProductionBuildingDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string buildingId;
        [SerializeField] private string displayName;

        [Header("Production")]
        [SerializeField] private ResourceType resourceType = ResourceType.Gold;
        [SerializeField] private float baseProductionPerSecond = 1f;
        [SerializeField] private float productionGrowthPerLevel = 0.18f;

        [Header("Upgrade")]
        [SerializeField] private int baseUpgradeCost = 25;
        [SerializeField] private float upgradeCostGrowth = 1.35f;
        [SerializeField] private int maxLevel = 100;

        [Header("Availability")]
        [SerializeField] private bool startsUnlocked = true;

        public string BuildingId => buildingId;
        public string DisplayName => displayName;
        public ResourceType ResourceType => resourceType;
        public float BaseProductionPerSecond => baseProductionPerSecond;
        public float ProductionGrowthPerLevel => productionGrowthPerLevel;
        public int BaseUpgradeCost => baseUpgradeCost;
        public float UpgradeCostGrowth => upgradeCostGrowth;
        public int MaxLevel => maxLevel;
        public bool StartsUnlocked => startsUnlocked;
    }
}
