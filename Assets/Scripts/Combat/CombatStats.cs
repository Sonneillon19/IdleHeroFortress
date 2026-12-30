using System;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Stores basic combat values for a combat entity.
    /// 
    /// This component should only hold stats.
    /// Combat behavior belongs to other components.
    /// </summary>
    [Serializable]
    public sealed class CombatStats
    {
        [Header("Health")]
        public int MaxHealth = 100;

        [Header("Attack")]
        public int AttackDamage = 10;
        public float AttackRange = 2f;
        public float AttackCooldown = 1f;

        [Header("Rewards")]
        public long GoldReward = 0;
    }
}
