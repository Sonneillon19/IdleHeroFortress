using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Represents a damage transaction.
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly GameObject Source;
        public readonly GameObject Target;

        public DamageInfo(int amount, GameObject source, GameObject target)
        {
            Amount = amount;
            Source = source;
            Target = target;
        }
    }
}