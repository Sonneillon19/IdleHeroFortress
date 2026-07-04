using UnityEngine;

namespace IdleHeroFortress.Fortress
{
    /// <summary>
    /// Static data for a fortress building.
    ///
    /// The Fortress Hub should read these definitions instead of hardcoding
    /// buildings in code.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BuildingDefinition",
        menuName = "Idle Hero Fortress/Fortress/Building Definition"
    )]
    public sealed class BuildingDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string buildingId;
        [SerializeField] private string displayName;
        [TextArea]
        [SerializeField] private string description;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;
        [SerializeField] private int sortOrder;

        [Header("Navigation")]
        [SerializeField] private string targetScreenId;
        [SerializeField] private bool comingSoon = true;

        [Header("Progression")]
        [SerializeField] private FortressBuildingCategory category = FortressBuildingCategory.Core;
        [SerializeField] private int unlockFortressLevel = 1;

        public string BuildingId => buildingId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public int SortOrder => sortOrder;
        public string TargetScreenId => targetScreenId;
        public bool ComingSoon => comingSoon;
        public FortressBuildingCategory Category => category;
        public int UnlockFortressLevel => unlockFortressLevel;
    }
}
