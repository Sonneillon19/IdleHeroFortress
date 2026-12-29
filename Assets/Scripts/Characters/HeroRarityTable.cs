using System;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    [Serializable]
    public struct HeroRarityStats
    {
        [Min(1)] public int BaseHealth;
        [Min(0)] public int BaseDamage;
        [Min(0)] public int HealthPerLevel;
        [Min(0)] public int DamagePerLevel;
        [Min(1)] public int UpgradeCostPerLevel;
        [Min(0.05f)] public float SkillCooldown;
        [Min(0)] public int SkillPower;
        [Min(0)] public int SkillPowerPerLevel;

        public int HealthAt(int level) => BaseHealth + (Math.Max(1, level) - 1) * HealthPerLevel;
        public int DamageAt(int level) => BaseDamage + (Math.Max(1, level) - 1) * DamagePerLevel;
    }

    public sealed class HeroRarityTable : ScriptableObject
    {
        [SerializeField] private HeroRarityStats common;
        [SerializeField] private HeroRarityStats uncommon;
        [SerializeField] private HeroRarityStats rare;
        [SerializeField] private HeroRarityStats epic;
        [SerializeField] private HeroRarityStats legendary;
        [SerializeField] private HeroRarityStats prismatic;

        private static HeroRarityTable shared;

        public static HeroRarityStats Get(HeroRarity rarity)
        {
            if (shared == null)
                shared = Resources.Load<HeroRarityTable>(nameof(HeroRarityTable));
            if (shared == null)
                throw new InvalidOperationException("Missing HeroRarityTable in Resources.");

            return rarity switch
            {
                HeroRarity.Uncommon => shared.uncommon,
                HeroRarity.Rare => shared.rare,
                HeroRarity.Epic => shared.epic,
                HeroRarity.Legendary => shared.legendary,
                HeroRarity.Prismatic => shared.prismatic,
                _ => shared.common
            };
        }
    }
}
