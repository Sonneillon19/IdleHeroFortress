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

        [Header("Progression")]
        public HeroRarity Rarity;
    }
}