using IdleHeroFortress.Combat;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyScalingComponent : MonoBehaviour
    {
        [SerializeField] private HealthComponent healthComponent;

        public void ApplyWaveScaling(int waveNumber)
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }

            CombatStats stats = healthComponent.GetStats();

            stats.MaxHealth = 50 + ((waveNumber - 1) * 20);
            stats.GoldReward = 10 + ((waveNumber - 1) * 5);

            healthComponent.ResetHealth();

            Debug.Log($"[EnemyScaling] Wave {waveNumber} | HP: {stats.MaxHealth} | Gold: {stats.GoldReward}");
        }
    }
}