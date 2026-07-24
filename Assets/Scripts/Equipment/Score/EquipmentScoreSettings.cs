using UnityEngine;

namespace IdleHeroFortress.Equipment.Score
{
    [CreateAssetMenu(
        fileName = "EquipmentScoreSettings",
        menuName = "Idle Hero Fortress/Equipment/Score/Score Settings")]
    public sealed class EquipmentScoreSettings : ScriptableObject
    {
        [Header("Core")]
        [Min(0f)] [SerializeField] private float baseScore = 10f;
        [Min(0f)] [SerializeField] private float scorePerLevel = 1f;
        [Min(0f)] [SerializeField] private float scorePerAffix = 5f;
        [Min(0f)] [SerializeField] private float scorePerPerfectAffixRoll = 10f;

        [Header("Stat Weights")]
        [Min(0f)] [SerializeField] private float healthFlatWeight = 0.10f;
        [Min(0f)] [SerializeField] private float damageFlatWeight = 1f;
        [Min(0f)] [SerializeField] private float attackCooldownPercentWeight = 3f;
        [Min(0f)] [SerializeField] private float attackRangeFlatWeight = 10f;

        public float BaseScore => Mathf.Max(0f, baseScore);
        public float ScorePerLevel => Mathf.Max(0f, scorePerLevel);
        public float ScorePerAffix => Mathf.Max(0f, scorePerAffix);
        public float ScorePerPerfectAffixRoll => Mathf.Max(0f, scorePerPerfectAffixRoll);
        public float HealthFlatWeight => Mathf.Max(0f, healthFlatWeight);
        public float DamageFlatWeight => Mathf.Max(0f, damageFlatWeight);
        public float AttackCooldownPercentWeight => Mathf.Max(0f, attackCooldownPercentWeight);
        public float AttackRangeFlatWeight => Mathf.Max(0f, attackRangeFlatWeight);

        public float GetStatWeight(EquipmentStatType statType)
        {
            return statType switch
            {
                EquipmentStatType.HealthFlat => HealthFlatWeight,
                EquipmentStatType.DamageFlat => DamageFlatWeight,
                EquipmentStatType.AttackCooldownPercent => AttackCooldownPercentWeight,
                EquipmentStatType.AttackRangeFlat => AttackRangeFlatWeight,
                _ => 0f
            };
        }
    }
}
