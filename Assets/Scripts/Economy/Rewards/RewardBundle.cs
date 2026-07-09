using System.Collections.Generic;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Economy.Rewards
{
    public sealed class RewardBundle
    {
        private readonly List<RewardAmount> rewards = new();

        public string SourceId { get; }
        public string DisplayName { get; }
        public IReadOnlyList<RewardAmount> Rewards => rewards;
        public bool HasRewards => rewards.Count > 0;

        public RewardBundle(string sourceId, string displayName)
        {
            SourceId = string.IsNullOrWhiteSpace(sourceId) ? "unknown_reward_source" : sourceId;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Rewards" : displayName;
        }

        public void AddReward(RewardAmount reward)
        {
            if (reward == null || !reward.IsValid)
                return;

            rewards.Add(reward);
        }

        public int GetTotalResource(ResourceType resourceType)
        {
            int total = 0;

            foreach (RewardAmount reward in rewards)
            {
                if (reward != null && reward.RewardType == RewardType.Resource && reward.ResourceType == resourceType)
                    total += reward.Amount;
            }

            return total;
        }

        public RewardBundle WithMultiplier(int multiplier)
        {
            int safeMultiplier = multiplier < 1 ? 1 : multiplier;
            RewardBundle multiplied = new RewardBundle(SourceId, DisplayName);

            foreach (RewardAmount reward in rewards)
            {
                if (reward != null)
                    multiplied.AddReward(reward.WithMultiplier(safeMultiplier));
            }

            return multiplied;
        }
    }
}
