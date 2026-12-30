using TMPro;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class DamagePopupUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text damageText;

        [Header("Timing")]
        [Min(0.1f)]
        [SerializeField] private float lifetime = 1f;
        [Range(0f, 1f)]
        [SerializeField] private float fadeStartNormalized = 0.55f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1f;
        [SerializeField] private float horizontalSpawnOffset = 0.22f;
        [SerializeField] private float horizontalDriftSpeed = 0.12f;

        [Header("Scale")]
        [Min(0f)]
        [SerializeField] private float popDuration = 0.16f;
        [SerializeField] private float initialScale = 0.75f;
        [SerializeField] private float peakScale = 1.15f;

        [Header("Text Style")]
        [SerializeField] private float normalFontSize = 18f;
        [SerializeField] private float skillFontSize = 20f;
        [SerializeField] private float healFontSize = 18f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color skillColor = Color.red;
        [SerializeField] private Color healColor = Color.green;

        private float timer;
        private float horizontalDirection;
        private Color activeColor;
        private Vector3 baseScale;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        public void Initialize(int damageAmount, bool isSkillDamage = false)
        {
            string text = isSkillDamage
                ? $"SKILL {ResourceAmountFormatter.FormatAmount(Mathf.Max(0, damageAmount))}"
                : ResourceAmountFormatter.FormatAmount(Mathf.Max(0, damageAmount));

            float fontSize = isSkillDamage ? skillFontSize : normalFontSize;
            Color color = isSkillDamage ? skillColor : normalColor;

            Configure(text, fontSize, color);
        }

        public void InitializeHeal(int healAmount)
        {
            Configure(
                $"+{ResourceAmountFormatter.FormatAmount(Mathf.Max(0, healAmount))}",
                healFontSize,
                healColor
            );
        }

        private void Configure(string text, float fontSize, Color color)
        {
            timer = 0f;
            horizontalDirection = Random.Range(-1f, 1f);
            transform.position += Vector3.right * Random.Range(
                -horizontalSpawnOffset,
                horizontalSpawnOffset
            );
            transform.localScale = baseScale * initialScale;

            activeColor = color;
            activeColor.a = 1f;

            if (damageText == null)
                return;

            damageText.text = text;
            damageText.fontSize = fontSize;
            damageText.color = activeColor;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            transform.position += (
                Vector3.up * moveSpeed
                + Vector3.right * horizontalDirection * horizontalDriftSpeed
            ) * deltaTime;

            timer += deltaTime;
            UpdateScale();
            UpdateFade();

            if (timer >= lifetime)
                Destroy(gameObject);
        }

        private void UpdateScale()
        {
            if (popDuration <= 0f)
            {
                transform.localScale = baseScale;
                return;
            }

            if (timer < popDuration * 0.5f)
            {
                float progress = timer / Mathf.Max(0.0001f, popDuration * 0.5f);
                float scale = Mathf.Lerp(initialScale, peakScale, progress);
                transform.localScale = baseScale * scale;
                return;
            }

            if (timer < popDuration)
            {
                float progress = (timer - popDuration * 0.5f)
                    / Mathf.Max(0.0001f, popDuration * 0.5f);
                float scale = Mathf.Lerp(peakScale, 1f, progress);
                transform.localScale = baseScale * scale;
                return;
            }

            transform.localScale = baseScale;
        }

        private void UpdateFade()
        {
            if (damageText == null)
                return;

            float safeLifetime = Mathf.Max(0.0001f, lifetime);
            float normalizedTime = Mathf.Clamp01(timer / safeLifetime);
            float safeFadeStart = Mathf.Clamp01(fadeStartNormalized);

            float alpha = normalizedTime <= safeFadeStart
                ? 1f
                : 1f - Mathf.InverseLerp(safeFadeStart, 1f, normalizedTime);

            Color color = activeColor;
            color.a = alpha;
            damageText.color = color;
        }
    }
}
