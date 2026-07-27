using IdleHeroFortress.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class HealthBarUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent targetHealth;
        [SerializeField] private Image fillImage;
        [SerializeField] private Image delayedFillImage;

        [Header("Animation")]
        [Min(0.1f)] [SerializeField] private float mainFillSpeed = 12f;
        [Min(0f)] [SerializeField] private float delayedDamageDelay = 0.12f;
        [Min(0.1f)] [SerializeField] private float delayedFillSpeed = 3f;

        [Header("Colors")]
        [Range(0f, 1f)] [SerializeField] private float mediumHealthThreshold = 0.60f;
        [Range(0f, 1f)] [SerializeField] private float lowHealthThreshold = 0.30f;
        [SerializeField] private Color highHealthColor = Color.green;
        [SerializeField] private Color mediumHealthColor = Color.yellow;
        [SerializeField] private Color lowHealthColor = Color.red;

        private float displayedHealth = 1f;
        private float delayedHealth = 1f;
        private float delayedTimer;
        private int previousHealth = -1;

        private void OnEnable()
        {
            SnapToCurrentHealth();
        }

        private void Update()
        {
            if (!TryGetHealthPercent(out float targetPercent))
                return;

            if (previousHealth >= 0 && targetHealth.CurrentHealth < previousHealth)
                delayedTimer = delayedDamageDelay;

            previousHealth = targetHealth.CurrentHealth;

            displayedHealth = Mathf.MoveTowards(
                displayedHealth,
                targetPercent,
                mainFillSpeed * Time.unscaledDeltaTime);

            if (delayedTimer > 0f)
            {
                delayedTimer -= Time.unscaledDeltaTime;
            }
            else
            {
                delayedHealth = Mathf.MoveTowards(
                    delayedHealth,
                    targetPercent,
                    delayedFillSpeed * Time.unscaledDeltaTime);
            }

            if (targetPercent > delayedHealth)
                delayedHealth = targetPercent;

            fillImage.fillAmount = displayedHealth;
            fillImage.color = ResolveColor(displayedHealth);

            if (delayedFillImage != null)
                delayedFillImage.fillAmount = Mathf.Max(displayedHealth, delayedHealth);
        }

        private void SnapToCurrentHealth()
        {
            if (!TryGetHealthPercent(out float percent))
                return;

            displayedHealth = percent;
            delayedHealth = percent;
            delayedTimer = 0f;
            previousHealth = targetHealth.CurrentHealth;

            fillImage.fillAmount = percent;
            fillImage.color = ResolveColor(percent);

            if (delayedFillImage != null)
                delayedFillImage.fillAmount = percent;
        }

        private bool TryGetHealthPercent(out float percent)
        {
            percent = 0f;

            if (targetHealth == null || fillImage == null)
                return false;

            CombatStats stats = targetHealth.GetStats();
            if (stats == null || stats.MaxHealth <= 0)
                return false;

            percent = Mathf.Clamp01((float)targetHealth.CurrentHealth / stats.MaxHealth);
            return true;
        }

        private Color ResolveColor(float healthPercent)
        {
            float safeMedium = Mathf.Max(lowHealthThreshold, mediumHealthThreshold);

            if (healthPercent > safeMedium)
                return highHealthColor;

            if (healthPercent > lowHealthThreshold)
                return mediumHealthColor;

            return lowHealthColor;
        }
    }
}
