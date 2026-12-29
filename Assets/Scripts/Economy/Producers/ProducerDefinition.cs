using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Economy.Producers
{
    [CreateAssetMenu(
        fileName = "ProducerDefinition",
        menuName = "Idle Hero Fortress/Economy/Producer Definition"
    )]
    public sealed class ProducerDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string producerId;
        [SerializeField] private string displayName;
        [SerializeField] [TextArea(2, 4)] private string description;
        [SerializeField] private string buildingId;
        [SerializeField] private int tier = 1;
        [SerializeField] private Sprite icon;
        [SerializeField] private Sprite lockedIcon;

        [Header("Production")]
        [SerializeField] private ResourceType resourceType = ResourceType.Gold;
        [SerializeField] private float baseProductionPerSecond = 1f;
        [SerializeField] private float productionGrowthPerLevel = 0.2f;

        [Header("Upgrade")]
        [SerializeField] private ResourceType upgradeCostResource = ResourceType.Gold;
        [SerializeField] private int baseUpgradeCost = 25;
        [SerializeField] private float upgradeCostGrowth = 1.35f;
        [SerializeField, Min(0)] private int extraCostPerLevelAfter100;
        [SerializeField] private int maxLevel = Progression.UpgradeBatch.MaxCharacterLevel;

        [Header("Unlock")]
        [SerializeField] private bool startsUnlocked = false;
        [SerializeField] private ResourceType unlockCostResource = ResourceType.Gold;
        [SerializeField] private int unlockCost = 100;

        public string ProducerId => producerId;
        public string DisplayName => displayName;
        public string Description => description;
        public string BuildingId => buildingId;
        public int Tier => tier;
        public Sprite Icon => icon;
        public Sprite LockedIcon => lockedIcon;
        public ResourceType ResourceType => resourceType;
        public float BaseProductionPerSecond => baseProductionPerSecond;
        public float ProductionGrowthPerLevel => productionGrowthPerLevel;
        public ResourceType UpgradeCostResource => upgradeCostResource;
        public int BaseUpgradeCost => baseUpgradeCost;
        public float UpgradeCostGrowth => upgradeCostGrowth;
        public int ExtraCostPerLevelAfter100 => extraCostPerLevelAfter100;
        public int MaxLevel => Mathf.Clamp(maxLevel, 1, Progression.UpgradeBatch.MaxCharacterLevel);
        public bool StartsUnlocked => startsUnlocked;
        public ResourceType UnlockCostResource => unlockCostResource;
        public int UnlockCost => unlockCost;
    }
}
