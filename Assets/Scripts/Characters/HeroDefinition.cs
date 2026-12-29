using UnityEngine;

namespace IdleHeroFortress.Characters
{
    [CreateAssetMenu(
        fileName = "HeroDefinition",
        menuName = "Idle Hero Fortress/Hero Definition")]
    public sealed class HeroDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string HeroId;
        [Header("Role")]
        public HeroRole Role;
        public string HeroName;
        [TextArea]
        public string Description;

        [Header("Combat")]
        public float AttackCooldown = 1f;
        public float AttackRange = 6f;

        [Header("Visuals")]
        public GameObject HeroPrefab;
        public Sprite Portrait;
        public Sprite CombatSprite;
        public Color VisualTint = Color.white;

        [Header("Progression")]
        public HeroRarity Rarity;
        public HeroRarityStats Stats => HeroRarityTable.Get(Rarity);

        [Header("Materials")]
        public Material HeroMaterial;

        [Header("Skill")]
        public string SkillName;
        [TextArea] public string SkillDescription;
        public HeroSkillType SkillType;
        [Min(0)] public int SkillPowerPerRank;
    }
}
