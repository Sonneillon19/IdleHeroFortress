using IdleHeroFortress.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class HealthBarUI : MonoBehaviour
    {
        [SerializeField] private HealthComponent targetHealth;
        [SerializeField] private Image fillImage;

        [Header("Colors")]
        [SerializeField] private Color highHealthColor = Color.green;
        [SerializeField] private Color mediumHealthColor = Color.yellow;
        [SerializeField] private Color lowHealthColor = Color.red;

        private void Update()
        {
            if (targetHealth == null || fillImage == null)
                return;

            CombatStats stats = targetHealth.GetStats();

            if (stats.MaxHealth <= 0)
                return;

            float healthPercent = (float)targetHealth.CurrentHealth / stats.MaxHealth;
            fillImage.fillAmount = healthPercent;

            if (healthPercent > 0.5f)
                fillImage.color = highHealthColor;
            else if (healthPercent > 0.25f)
                fillImage.color = mediumHealthColor;
            else
                fillImage.color = lowHealthColor;
        }
    }
}