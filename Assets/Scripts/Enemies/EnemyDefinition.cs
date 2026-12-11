using IdleHeroFortress.Loot;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    [CreateAssetMenu(
        fileName = "NewEnemyDefinition",
        menuName = "Idle Hero Fortress/Enemies/Enemy Definition"
    )]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string EnemyId;
        public string DisplayName;

        [Header("Prefab")]
        public GameObject Prefab;

        [Header("Presentation")]
        public Sprite Portrait;
        public Sprite CombatSprite;

        [Header("Base Stats")]
        public int MaxHealth = 50;
        public int AttackDamage = 5;
        public float AttackRange = 1.5f;
        public float AttackCooldown = 1.5f;
        public float MoveSpeed = 1.5f;

        [Header("Legacy Rewards")]
        [Tooltip("Used only when Loot Table is not assigned.")]
        public int GoldReward = 1;

        [Header("Loot")]
        [Tooltip("When assigned, this table replaces the legacy Gold Reward for this enemy.")]
        public LootTable LootTable;

        [Header("Wave Rules")]
        public int MinWave = 1;
        public bool IsBoss;

        public bool UsesLootFramework => LootTable != null;
    }
}
