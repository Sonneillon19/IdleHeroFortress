using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class BossTimerUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private GameObject root;
        [SerializeField] private string prefix = "Boss: ";

        private void Awake()
        {
            if (root == null)
                root = gameObject;

            SetVisible(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BossTimerChangedEvent>(OnTimerChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BossTimerChangedEvent>(OnTimerChanged);
        }

        private void OnTimerChanged(BossTimerChangedEvent eventData)
        {
            SetVisible(eventData.IsRunning);

            if (!eventData.IsRunning || timerText == null)
                return;

            timerText.text = $"{prefix}{eventData.RemainingSeconds:0.0}s";
        }

        private void SetVisible(bool visible)
        {
            if (root != null && root != gameObject)
                root.SetActive(visible);
            else if (timerText != null)
                timerText.gameObject.SetActive(visible);
        }
    }
}
