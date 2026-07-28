using System.Collections.Generic;
using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Progression.Prestige
{
    [CreateAssetMenu(
        fileName = "TerritoryPrestigeSettings_Default",
        menuName = "Idle Hero Fortress/Prestige/Territory Prestige Settings")]
    public sealed class TerritoryPrestigeSettings : ScriptableObject
    {
        [Header("Eligibility")]
        [Min(2)] public int MinimumCycleWave = 25;

        [Header("Reward Curve")]
        [Min(1)] public int WaveInterval = 10;
        [Min(0.1f)] public float RewardExponent = 1.35f;
        [Min(1)] public long MinimumReward = 1;

        [Header("Territory Currency Presentation")]
        public string DefaultCurrencyName = "Legacy Essence";
        public Sprite DefaultCurrencyIcon;

        [Header("Reset Policy")]
        [Tooltip("Only resources listed here are reset. Gems are always protected even if accidentally added.")]
        public List<ResourceType> ResourcesResetToZero = new() { ResourceType.Gold };

        [Header("Safety")]
        public bool SaveImmediately = true;
        public bool LogOperations = true;

        public int SafeMinimumCycleWave => Mathf.Max(2, MinimumCycleWave);
        public int SafeWaveInterval => Mathf.Max(1, WaveInterval);
        public float SafeRewardExponent => Mathf.Max(0.1f, RewardExponent);
        public long SafeMinimumReward => System.Math.Max(1L, MinimumReward);

#if UNITY_EDITOR
        private void OnValidate()
        {
            MinimumCycleWave = Mathf.Max(2, MinimumCycleWave);
            WaveInterval = Mathf.Max(1, WaveInterval);
            RewardExponent = Mathf.Max(0.1f, RewardExponent);
            MinimumReward = System.Math.Max(1L, MinimumReward);
            ResourcesResetToZero ??= new List<ResourceType>();
            ResourcesResetToZero.RemoveAll(resource => resource == ResourceType.Gems);
        }
#endif
    }
}
