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

        [Header("Base Stats")]
        public int MaxHealth = 50;
        public int AttackDamage = 5;
        public float AttackRange = 1.5f;
        public float AttackCooldown = 1.5f;
        public float MoveSpeed = 1.5f;

        [Header("Rewards")]
        public int GoldReward = 1;

        [Header("Wave Rules")]
        public int MinWave = 1;
        public bool IsBoss;
    }
}