using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class BossTimerUI : MonoBehaviour
    {
        [Header("Existing References")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private GameObject root;
        [SerializeField] private string prefix = "Boss: ";

        [Header("Warning Feedback")]
        [Min(0.1f)] [SerializeField] private float warningThresholdSeconds = 5f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.35f, 0.25f, 1f);
        [Min(0.1f)] [SerializeField] private float pulseSpeed = 7f;
        [Range(0f, 0.25f)] [SerializeField] private float pulseScaleAmount = 0.08f;

        private RectTransform timerRect;
        private Vector3 baseScale = Vector3.one;
        private bool warningActive;

        private void Awake()
        {
            if (root == null)
                root = gameObject;

            if (timerText != null)
            {
                timerRect = timerText.rectTransform;
                baseScale = timerRect.localScale;
                normalColor = timerText.color;
            }

            SetVisible(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BossTimerChangedEvent>(OnTimerChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BossTimerChangedEvent>(OnTimerChanged);
            ResetVisualState();
        }

        private void Update()
        {
            if (!warningActive || timerRect == null)
                return;

            float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
            timerRect.localScale = baseScale * (1f + pulse * pulseScaleAmount);
        }

        private void OnTimerChanged(BossTimerChangedEvent eventData)
        {
            SetVisible(eventData.IsRunning);

            if (!eventData.IsRunning || timerText == null)
            {
                ResetVisualState();
                return;
            }

            string label = string.IsNullOrWhiteSpace(eventData.BossName) ? prefix : $"{eventData.BossName} · ";
            timerText.text = $"{label}{eventData.RemainingSeconds:0.0}s";
            warningActive = eventData.RemainingSeconds <= warningThresholdSeconds;
            timerText.color = warningActive ? warningColor : normalColor;

            if (!warningActive && timerRect != null)
                timerRect.localScale = baseScale;
        }

        private void SetVisible(bool visible)
        {
            if (root != null && root != gameObject)
                root.SetActive(visible);
            else if (timerText != null)
                timerText.gameObject.SetActive(visible);
        }

        private void ResetVisualState()
        {
            warningActive = false;

            if (timerText != null)
                timerText.color = normalColor;

            if (timerRect != null)
                timerRect.localScale = baseScale;
        }
    }
}
