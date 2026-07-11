using UnityEngine;

namespace IdleHeroFortress.UI.Notifications
{
    public readonly struct NotificationRequest
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Message;
        public readonly NotificationCategory Category;
        public readonly Sprite Icon;
        public readonly float Duration;

        public NotificationRequest(
            string id,
            string title,
            string message,
            NotificationCategory category,
            Sprite icon = null,
            float duration = 3f)
        {
            Id = string.IsNullOrWhiteSpace(id) ? System.Guid.NewGuid().ToString("N") : id;
            Title = string.IsNullOrWhiteSpace(title) ? "Notification" : title;
            Message = message ?? string.Empty;
            Category = category;
            Icon = icon;
            Duration = Mathf.Max(0.5f, duration);
        }
    }
}
