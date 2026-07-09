using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Economy.Rewards
{
    [CreateAssetMenu(
        fileName = "RewardDefinition",
        menuName = "Idle Hero Fortress/Economy/Reward Definition"
    )]
    public sealed class RewardDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string rewardId;
        [SerializeField] private string displayName = "Rewards";
        [SerializeField] [TextArea(2, 4)] private string description;

        [Header("Rewards")]
        [SerializeField] private List<RewardEntry> rewards = new();

        public string RewardId => rewardId;
        public string DisplayName => displayName;
        public string Description => description;
        public IReadOnlyList<RewardEntry> Rewards => rewards;

        public RewardBundle BuildBundle(int multiplier = 1)
        {
            int safeMultiplier = Mathf.Max(1, multiplier);
            RewardBundle bundle = new RewardBundle(rewardId, displayName);

            foreach (RewardEntry reward in rewards)
            {
                if (reward == null || !reward.IsValid)
                    continue;

                bundle.AddReward(new RewardAmount(
                    reward.RewardType,
                    reward.ResourceType,
                    reward.RewardId,
                    reward.Amount * safeMultiplier
                ));
            }

            return bundle;
        }
    }
}
