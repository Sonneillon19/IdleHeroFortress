using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Loot;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.UI.Notifications
{
    public sealed class LootNotificationBridge : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField, Min(0.5f)] private float duration = 2f;
        [SerializeField] private bool includeSourceInMessage;

        private void OnEnable()
        {
            EventBus.Subscribe<LootGrantedEvent>(OnLootGranted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LootGrantedEvent>(OnLootGranted);
        }

        private void OnLootGranted(LootGrantedEvent eventData)
        {
            if (NotificationQueue.Instance == null)
                return;

            LootGrantResult grant = eventData.GrantResult;
            LootDefinition definition = grant?.LootResult?.Definition;

            if (definition == null || grant == null || !grant.HasGrantedAnything)
                return;

            string title = $"+{ResourceAmountFormatter.FormatAmount(grant.GrantedAmount)} {definition.DisplayName}";
            string message = includeSourceInMessage
                ? $"Obtained from {eventData.Context?.SourceId ?? "loot"}."
                : definition.Description;
            string id = $"loot:{definition.LootId}:{System.Guid.NewGuid():N}";

            NotificationQueue.Instance.Enqueue(new NotificationRequest(
                id,
                title,
                message,
                NotificationCategory.RewardGranted,
                definition.Icon,
                duration));
        }
    }
}
