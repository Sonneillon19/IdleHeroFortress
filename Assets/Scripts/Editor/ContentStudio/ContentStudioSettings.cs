#if UNITY_EDITOR
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public sealed class ContentStudioSettings : ScriptableObject
    {
        [Header("Content Roots")]
        public string HeroesRoot = "Assets/GameContent/Heroes";
        public string EnemiesRoot = "Assets/GameContent/Enemies";
        public string EquipmentRoot = "Assets/GameContent/Equipment";
        public string ProducersRoot = "Assets/GameContent/Producers";
        public string TerritoriesRoot = "Assets/GameContent/Territories";
        public string LootRoot = "Assets/GameContent/Loot";
        public string MissionsRoot = "Assets/GameContent/Missions";

        [Header("Databases")]
        public HeroDatabase HeroDatabase;
        public EquipmentDatabase EquipmentDatabase;
        public ProducerDatabase ProducerDatabase;

        [Header("Prefab Templates")]
        [Tooltip("Optional. If assigned, newly created hero prefabs are copied from this configured template.")]
        public GameObject HeroPrefabTemplate;

        [Tooltip("Optional. If assigned, newly created enemy prefabs are copied from this configured template.")]
        public GameObject EnemyPrefabTemplate;

        [Header("Behavior")]
        public bool AutoPingCreatedAsset = true;
        public bool AutoSelectCreatedAsset = true;
        public bool CreateSupportFolders = true;
        public bool ConfirmDestructiveActions = true;
    }
}
#endif
