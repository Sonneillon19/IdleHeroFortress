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
        public int BaseHealth = 100;
        public int BaseDamage = 10;
        public float AttackCooldown = 1f;
        public float AttackRange = 6f;

        [Header("Visuals")]
        public GameObject HeroPrefab;
        public Sprite Portrait;
        public Sprite CombatSprite;
        public Color VisualTint = Color.white;

        [Header("Progression")]
        public HeroRarity Rarity;

        [Header("Materials")]
        public Material HeroMaterial;

        [Header("Skill")]
        public HeroSkillType SkillType;
        public float SkillCooldown = 5f;
        public int SkillPower = 20;
        [Min(0)] public int SkillPowerPerLevel;
        [Min(0)] public int SkillPowerPerRank;
    }
}
