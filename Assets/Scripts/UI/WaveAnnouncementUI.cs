using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Combat;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    /// <summary>
    /// Non-blocking wave and boss announcement. Attach to an existing HUD Canvas.
    /// </summary>
    public sealed class WaveAnnouncementUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CanvasGroup rootCanvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private RectTransform animatedRoot;
        [SerializeField] private WaveManager waveManager;

        [Header("Text")]
        [SerializeField] private string waveFormat = "WAVE {0}";
        [SerializeField] private string bossTitle = "BOSS INCOMING";
        [SerializeField] private string bossSubtitle = "WAVE {0}";

        [Header("Timing")]
        [Min(0.01f)] [SerializeField] private float fadeInDuration = 0.16f;
        [Min(0f)] [SerializeField] private float holdDuration = 0.55f;
        [Min(0.01f)] [SerializeField] private float fadeOutDuration = 0.3f;
        [SerializeField] private Vector3 startScale = new(0.88f, 0.88f, 1f);

        [Header("Optional Colors")]
        [SerializeField] private Color normalWaveColor = Color.white;
        [SerializeField] private Color bossWaveColor = new(1f, 0.35f, 0.2f, 1f);

        private Coroutine animationRoutine;

        private void Awake()
        {
            if (rootCanvasGroup == null)
                rootCanvasGroup = GetComponent<CanvasGroup>();

            if (animatedRoot == null)
                animatedRoot = transform as RectTransform;

            if (waveManager == null)
                waveManager = FindFirstObjectByType<WaveManager>();

            SetHiddenImmediate();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            bool isBoss = waveManager != null && waveManager.IsBossWave;

            string title = isBoss ? bossTitle : string.Format(waveFormat, eventData.WaveNumber);
            string subtitle = isBoss ? string.Format(bossSubtitle, eventData.WaveNumber) : string.Empty;
            Color color = isBoss ? bossWaveColor : normalWaveColor;
            Show(title, subtitle, color);
        }

        public void Show(string title, string subtitle, Color titleColor)
        {
            if (titleText != null)
            {
                titleText.text = title ?? string.Empty;
                titleText.color = titleColor;
            }

            if (subtitleText != null)
            {
                subtitleText.text = subtitle ?? string.Empty;
                subtitleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(subtitle));
            }

            if (animationRoutine != null)
                StopCoroutine(animationRoutine);

            animationRoutine = StartCoroutine(AnimateRoutine());
        }

        private IEnumerator AnimateRoutine()
        {
            if (rootCanvasGroup == null)
                yield break;

            rootCanvasGroup.gameObject.SetActive(true);
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = false;

            if (animatedRoot != null)
                animatedRoot.localScale = startScale;

            yield return Animate(0f, 1f, startScale, Vector3.one, fadeInDuration);

            if (holdDuration > 0f)
                yield return new WaitForSeconds(holdDuration);

            yield return Animate(1f, 0f, Vector3.one, Vector3.one, fadeOutDuration);
            SetHiddenImmediate();
            animationRoutine = null;
        }

        private IEnumerator Animate(
            float startAlpha,
            float endAlpha,
            Vector3 fromScale,
            Vector3 toScale,
            float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float normalized = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - normalized, 3f);
                rootCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);

                if (animatedRoot != null)
                    animatedRoot.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);

                yield return null;
            }

            rootCanvasGroup.alpha = endAlpha;
            if (animatedRoot != null)
                animatedRoot.localScale = toScale;
        }

        private void SetHiddenImmediate()
        {
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = false;
                rootCanvasGroup.interactable = false;
            }

            if (animatedRoot != null)
                animatedRoot.localScale = Vector3.one;
        }
    }
}
