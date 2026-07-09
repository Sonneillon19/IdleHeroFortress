using System;
using IdleHeroFortress.Economy.Resources;
using UnityEngine;

namespace IdleHeroFortress.Economy.Rewards
{
    [Serializable]
    public sealed class RewardAmount
    {
        public RewardType RewardType { get; }
        public ResourceType ResourceType { get; }
        public string RewardId { get; }
        public int Amount { get; }

        public bool IsResource => RewardType == RewardType.Resource;
        public bool IsValid => Amount > 0;

        public RewardAmount(
            RewardType rewardType,
            ResourceType resourceType,
            string rewardId,
            int amount
        )
        {
            RewardType = rewardType;
            ResourceType = resourceType;
            RewardId = rewardId;
            Amount = Mathf.Max(0, amount);
        }

        public RewardAmount WithMultiplier(int multiplier)
        {
            int safeMultiplier = Mathf.Max(1, multiplier);
            return new RewardAmount(
                RewardType,
                ResourceType,
                RewardId,
                Amount * safeMultiplier
            );
        }
    }
}
