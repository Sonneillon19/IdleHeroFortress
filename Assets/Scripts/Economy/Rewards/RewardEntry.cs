using System;
using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Economy.Rewards
{
    [Serializable]
    public sealed class RewardEntry
    {
        [SerializeField] private RewardType rewardType = RewardType.Resource;
        [SerializeField] private ResourceType resourceType = ResourceType.Gold;
        [SerializeField] private string rewardId;
        [SerializeField] private int amount = 1;

        public RewardType RewardType => rewardType;
        public ResourceType ResourceType => resourceType;
        public string RewardId => rewardId;
        public int Amount => Mathf.Max(0, amount);

        public bool IsValid => Amount > 0 && IsSupportedForMvp();

        private bool IsSupportedForMvp()
        {
            switch (rewardType)
            {
                case RewardType.Resource:
                    return true;

                default:
                    return !string.IsNullOrWhiteSpace(rewardId);
            }
        }
    }
}
