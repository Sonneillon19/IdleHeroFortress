using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Loot.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Loot
{
    public sealed class RewardPopupUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject visualRoot;

        [Header("Content")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text classificationText;
        [SerializeField] private TMP_Text detailsText;
        [SerializeField] private TMP_Text queueText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image rarityAccentImage;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button skipAllButton;

        [Header("MVP Animation")]
        [Min(0f)]
        [SerializeField] private float fadeDuration = 0.15f;
        [SerializeField] private bool useUnscaledTime = true;

        private LootPresentationRequest activeRequest;
        private Coroutine transitionRoutine;
        private Coroutine autoCloseRoutine;

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = gameObject;
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (continueButton != null)
                continueButton.onClick.AddListener(Continue);
            if (skipAllButton != null)
                skipAllButton.onClick.AddListener(SkipAll);

            SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LootPresentationStartedEvent>(OnPresentationStarted);
            EventBus.Subscribe<LootPresentationCompletedEvent>(OnPresentationCompleted);
            LootPresentationService.Instance?.ReplayCurrent();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LootPresentationStartedEvent>(OnPresentationStarted);
            EventBus.Unsubscribe<LootPresentationCompletedEvent>(OnPresentationCompleted);
        }

        private void OnPresentationStarted(LootPresentationStartedEvent eventData)
        {
            LootPresentationRequest request = eventData.Request;
            if (request == null || request.Channel != LootPresentationChannel.RewardPopup)
                return;

            activeRequest = request;
            Bind(request, eventData.RemainingQueueCount);
            StartTransition(show: true);
            StartAutoCloseIfNeeded(request);
        }

        private void OnPresentationCompleted(LootPresentationCompletedEvent eventData)
        {
            if (activeRequest == null || eventData.Request == null ||
                activeRequest.RequestId != eventData.Request.RequestId)
                return;

            activeRequest = null;
            StopAutoClose();
            StartTransition(show: false);
        }

        private void Bind(LootPresentationRequest request, int remainingQueueCount)
        {
            SetText(titleText, request.Title);
            SetText(itemNameText, request.DisplayName);
            SetText(classificationText, request.Classification);
            SetText(detailsText, request.Details);
            SetText(queueText, remainingQueueCount > 0 ? $"{remainingQueueCount} more reward" + (remainingQueueCount == 1 ? string.Empty : "s") : string.Empty);

            if (iconImage != null)
            {
                iconImage.sprite = request.Icon;
                iconImage.enabled = request.Icon != null;
                iconImage.preserveAspect = true;
            }

            Color rarityColor = request.HasEquipmentRarity
                ? GetRarityColor(request.EquipmentRarity)
                : new Color32(220, 220, 220, 255);

            if (rarityAccentImage != null)
                rarityAccentImage.color = rarityColor;
            if (classificationText != null)
                classificationText.color = rarityColor;
        }

        private void SkipAll()
        {
            StopAutoClose();
            LootPresentationService.Instance?.SkipAll();
        }

        private void StartAutoCloseIfNeeded(LootPresentationRequest request)
        {
            StopAutoClose();
            if (request != null && request.AutoClose && request.AutoCloseDelay > 0f)
                autoCloseRoutine = StartCoroutine(AutoCloseRoutine(request.RequestId, request.AutoCloseDelay));
        }

        private IEnumerator AutoCloseRoutine(string requestId, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            autoCloseRoutine = null;
            LootPresentationService.Instance?.CompleteCurrent(requestId);
        }

        private void StopAutoClose()
        {
            if (autoCloseRoutine == null)
                return;
            StopCoroutine(autoCloseRoutine);
            autoCloseRoutine = null;
        }

        private void Continue()
        {
            if (activeRequest == null)
                return;

            if (continueButton != null)
                continueButton.interactable = false;

            LootPresentationService.Instance?.CompleteCurrent(activeRequest.RequestId);
        }

        private void StartTransition(bool show)
        {
            if (transitionRoutine != null)
                StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(FadeRoutine(show));
        }

        private IEnumerator FadeRoutine(bool show)
        {
            if (visualRoot != null && visualRoot != gameObject && show)
                visualRoot.SetActive(true);
            if (continueButton != null)
                continueButton.interactable = show;

            if (canvasGroup == null || fadeDuration <= 0f)
            {
                SetVisibleImmediate(show);
                transitionRoutine = null;
                yield break;
            }

            canvasGroup.blocksRaycasts = show;
            canvasGroup.interactable = show;
            float start = canvasGroup.alpha;
            float target = show ? 1f : 0f;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            canvasGroup.alpha = target;
            if (!show && visualRoot != null && visualRoot != gameObject)
                visualRoot.SetActive(false);
            transitionRoutine = null;
        }

        private void SetVisibleImmediate(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
            if (visualRoot != null && visualRoot != gameObject)
                visualRoot.SetActive(visible);
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null)
                target.text = value ?? string.Empty;
        }

        private static Color GetRarityColor(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Uncommon => new Color32(74, 201, 98, 255),
            EquipmentRarity.Rare => new Color32(74, 144, 226, 255),
            EquipmentRarity.Epic => new Color32(174, 92, 230, 255),
            EquipmentRarity.Legendary => new Color32(236, 164, 55, 255),
            EquipmentRarity.Mythic => new Color32(224, 72, 72, 255),
            _ => new Color32(220, 220, 220, 255)
        };

        private void OnDestroy()
        {
            if (continueButton != null)
                continueButton.onClick.RemoveListener(Continue);
            if (skipAllButton != null)
                skipAllButton.onClick.RemoveListener(SkipAll);
        }
    }
}
