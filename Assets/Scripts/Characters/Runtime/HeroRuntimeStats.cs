namespace IdleHeroFortress.Characters.Runtime
{
    public readonly struct HeroRuntimeStats
    {
        public readonly int Level;
        public readonly int MaxHealth;
        public readonly int AttackDamage;
        public readonly float AttackCooldown;
        public readonly float AttackRange;
        public readonly int UpgradeCost;

        public HeroRuntimeStats(
            int level,
            int maxHealth,
            int attackDamage,
            float attackCooldown,
            float attackRange,
            int upgradeCost
        )
        {
            Level = level;
            MaxHealth = maxHealth;
            AttackDamage = attackDamage;
            AttackCooldown = attackCooldown;
            AttackRange = attackRange;
            UpgradeCost = upgradeCost;
        }
    }
}
