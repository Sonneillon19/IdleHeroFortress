using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly GameObject Source;
        public readonly GameObject Target;
        public readonly bool IsSkillDamage;

        public DamageInfo(
            int amount,
            GameObject source,
            GameObject target,
            bool isSkillDamage = false)
        {
            Amount = amount;
            Source = source;
            Target = target;
            IsSkillDamage = isSkillDamage;
        }
    }
}