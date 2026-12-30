using System.Text;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Rewards;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.UI.Notifications
{
    public sealed class TerritoryRewardNotificationBridge : MonoBehaviour
    {
        [SerializeField] private float normalRewardDuration = 2f;
        [SerializeField] private float bossRewardDuration = 4f;
        [SerializeField] private Sprite rewardIcon;
        [SerializeField] private bool showNormalEncounterRewards;

        private void OnEnable()
        {
            EventBus.Subscribe<TerritoryEncounterRewardResolvedEvent>(OnRewardResolved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TerritoryEncounterRewardResolvedEvent>(OnRewardResolved);
        }

        private void OnRewardResolved(TerritoryEncounterRewardResolvedEvent eventData)
        {
            if (eventData.Encounter == null || eventData.Bundle == null || !eventData.Bundle.HasRewards)
                return;

            bool isBoss = eventData.Encounter.Context != null && eventData.Encounter.Context.IsBoss;

            if (!isBoss && !showNormalEncounterRewards)
                return;

            NotificationQueue queue = NotificationQueue.Instance;

            if (queue == null)
                return;

            queue.Enqueue(new NotificationRequest(
                $"territory-reward:{eventData.Encounter.RuntimeId}",
                isBoss ? "Boss Defeated" : "Rewards Obtained",
                BuildMessage(eventData.Bundle),
                NotificationCategory.RewardGranted,
                rewardIcon,
                isBoss ? bossRewardDuration : normalRewardDuration));
        }

        private static string BuildMessage(RewardBundle bundle)
        {
            StringBuilder builder = new();

            for (int i = 0; i < bundle.Rewards.Count; i++)
            {
                RewardAmount reward = bundle.Rewards[i];

                if (reward == null || !reward.IsValid)
                    continue;

                if (builder.Length > 0)
                    builder.Append("  •  ");

                builder.Append('+')
                    .Append(ResourceAmountFormatter.FormatAmount(reward.Amount))
                    .Append(' ')
                    .Append(reward.ResourceType);
            }

            return builder.Length > 0 ? builder.ToString() : "Rewards granted";
        }
    }
}
