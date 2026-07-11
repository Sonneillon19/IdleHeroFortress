using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Notifications
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NotificationToastUI : MonoBehaviour
    {
        [Header("Text")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;

        [Header("Optional Visuals")]
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject missionCompletedState;
        [SerializeField] private GameObject achievementState;
        [SerializeField] private GameObject rewardState;

        [Header("Animation")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

        private CanvasGroup canvasGroup;
        private Coroutine animationRoutine;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            SetImmediateHidden();
        }

        public IEnumerator Present(NotificationRequest request)
        {
            Bind(request);

            if (animationRoutine != null)
                StopCoroutine(animationRoutine);

            yield return FadeTo(1f, fadeDuration);
            yield return new WaitForSecondsRealtime(request.Duration);
            yield return FadeTo(0f, fadeDuration);
        }

        public void HideImmediate()
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }

            SetImmediateHidden();
        }

        private void Bind(NotificationRequest request)
        {
            if (titleText != null)
                titleText.text = request.Title;

            if (messageText != null)
            {
                messageText.text = request.Message;
                messageText.gameObject.SetActive(!string.IsNullOrWhiteSpace(request.Message));
            }

            if (iconImage != null)
            {
                iconImage.sprite = request.Icon;
                iconImage.gameObject.SetActive(request.Icon != null);
            }

            if (missionCompletedState != null)
                missionCompletedState.SetActive(request.Category == NotificationCategory.MissionCompleted);

            if (achievementState != null)
                achievementState.SetActive(request.Category == NotificationCategory.AchievementUnlocked);

            if (rewardState != null)
                rewardState.SetActive(request.Category == NotificationCategory.RewardGranted);
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            float startAlpha = canvasGroup.alpha;

            canvasGroup.blocksRaycasts = targetAlpha > 0f;
            canvasGroup.interactable = false;

            if (duration <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
            canvasGroup.blocksRaycasts = targetAlpha > 0f;
        }

        private void SetImmediateHidden()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
