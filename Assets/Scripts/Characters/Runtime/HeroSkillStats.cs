using System;
using UnityEngine;

namespace IdleHeroFortress.Characters.Runtime
{
    public readonly struct HeroSkillStats
    {
        public HeroSkillType Type { get; }
        public int Power { get; }
        public float Cooldown { get; }

        public int DamageHits => Type switch
        {
            HeroSkillType.PowerStrike => 1,
            HeroSkillType.QuickShot => 2,
            _ => 0
        };

        public int Healing => Type == HeroSkillType.Heal ? Power : 0;

        private HeroSkillStats(HeroSkillType type, int power, float cooldown)
        {
            Type = type;
            Power = power;
            Cooldown = cooldown;
        }

        public static HeroSkillStats Calculate(HeroDefinition definition, int heroLevel, int skillRank, float healingMultiplier = 1f)
        {
            if (definition == null || definition.SkillType == HeroSkillType.None)
                return default;

            long levelGrowth = (long)(Math.Max(1, heroLevel) - 1) * Math.Max(0, definition.SkillPowerPerLevel);
            long rankGrowth = (long)(Math.Max(1, skillRank) - 1) * Math.Max(0, definition.SkillPowerPerRank);
            int power = (int)Math.Min(int.MaxValue, Math.Max(0, definition.SkillPower) + levelGrowth + rankGrowth);
            if (definition.SkillType == HeroSkillType.Heal)
                power = (int)Math.Min(int.MaxValue, Math.Round(power * (double)healingMultiplier));
            return new HeroSkillStats(definition.SkillType, power, Mathf.Max(0.05f, definition.SkillCooldown));
        }
    }
}
