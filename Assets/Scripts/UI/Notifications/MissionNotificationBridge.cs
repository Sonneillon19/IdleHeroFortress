using System.Collections;
using UnityEngine;

namespace IdleHeroFortress.UI.Notifications
{
    public sealed class MissionNotificationBridge : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField] private float missionDuration = 3f;
        [SerializeField] private float achievementDuration = 4f;
        [SerializeField] private Sprite missionIcon;
        [SerializeField] private Sprite achievementIcon;

        private MissionSystem subscribedSystem;
        private Coroutine initializationRoutine;

        private void OnEnable()
        {
            initializationRoutine = StartCoroutine(SubscribeWhenReady());
        }

        private void OnDisable()
        {
            if (initializationRoutine != null)
            {
                StopCoroutine(initializationRoutine);
                initializationRoutine = null;
            }

            Unsubscribe();
        }

        private IEnumerator SubscribeWhenReady()
        {
            while (MissionSystem.Instance == null)
                yield return null;

            subscribedSystem = MissionSystem.Instance;
            subscribedSystem.MissionCompleted += OnMissionCompleted;
            initializationRoutine = null;
        }

        private void Unsubscribe()
        {
            if (subscribedSystem == null)
                return;

            subscribedSystem.MissionCompleted -= OnMissionCompleted;
            subscribedSystem = null;
        }

        private void OnMissionCompleted(MissionCompletedEvent eventData)
        {
            if (NotificationQueue.Instance == null || subscribedSystem == null)
                return;

            MissionDatabase database = subscribedSystem.Database;
            MissionDefinition definition = database != null ? database.GetById(eventData.MissionId) : null;

            string displayName = definition != null && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName
                : eventData.MissionId;

            bool isAchievement = definition != null && definition.MissionType == MissionType.Achievement;

            NotificationRequest request = new NotificationRequest(
                id: $"mission-completed:{eventData.MissionId}",
                title: isAchievement ? "Achievement Unlocked" : "Mission Completed",
                message: displayName,
                category: isAchievement
                    ? NotificationCategory.AchievementUnlocked
                    : NotificationCategory.MissionCompleted,
                icon: isAchievement ? achievementIcon : missionIcon,
                duration: isAchievement ? achievementDuration : missionDuration);

            NotificationQueue.Instance.Enqueue(request);
        }
    }
}
