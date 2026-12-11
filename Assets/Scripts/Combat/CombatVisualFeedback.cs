using System.Collections;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class CombatVisualFeedback : MonoBehaviour
    {
        [Header("Visual Root")]
        [Tooltip("Assign the Visual child only. Do not assign the enemy root or the health bar will also animate.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer[] spriteRenderers;

        [Header("Hit")]
        [Min(0.01f)] [SerializeField] private float hitDuration = 0.10f;
        [Range(0f, 0.30f)] [SerializeField] private float hitScaleAmount = 0.08f;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.55f, 0.55f, 1f);

        [Header("Death")]
        [Min(0.05f)] [SerializeField] private float deathDuration = 0.22f;
        [Range(0.1f, 1f)] [SerializeField] private float deathEndScale = 0.70f;

        private Vector3 originalScale;
        private Color[] originalColors;
        private Coroutine hitRoutine;
        private bool dying;

        public float DeathDuration => deathDuration;

        public void RegisterSpriteRenderer(SpriteRenderer renderer)
        {
            int index = spriteRenderers.Length;
            System.Array.Resize(ref spriteRenderers, index + 1);
            System.Array.Resize(ref originalColors, index + 1);
            spriteRenderers[index] = renderer;
            originalColors[index] = renderer.color;
        }

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = transform;

            if (spriteRenderers == null || spriteRenderers.Length == 0)
                spriteRenderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);

            originalScale = visualRoot.localScale;
            CacheOriginalColors();
        }

        private void OnEnable()
        {
            dying = false;

            if (visualRoot != null)
                visualRoot.localScale = originalScale;

            RestoreColors(1f);
        }

        public void PlayHit()
        {
            if (dying || !isActiveAndEnabled)
                return;

            if (hitRoutine != null)
                StopCoroutine(hitRoutine);

            hitRoutine = StartCoroutine(HitRoutine());
        }

        public void PlayDeath()
        {
            if (dying || !isActiveAndEnabled)
                return;

            dying = true;

            if (hitRoutine != null)
                StopCoroutine(hitRoutine);

            StartCoroutine(DeathRoutine());
        }

        private IEnumerator HitRoutine()
        {
            float elapsed = 0f;
            Vector3 peakScale = originalScale * (1f + hitScaleAmount);

            while (elapsed < hitDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / hitDuration);
                float pulse = Mathf.Sin(normalized * Mathf.PI);

                visualRoot.localScale = Vector3.LerpUnclamped(originalScale, peakScale, pulse);
                ApplyFlash(pulse);
                yield return null;
            }

            visualRoot.localScale = originalScale;
            RestoreColors(1f);
            hitRoutine = null;
        }

        private IEnumerator DeathRoutine()
        {
            float elapsed = 0f;
            Vector3 startScale = visualRoot.localScale;
            Vector3 endScale = originalScale * deathEndScale;

            while (elapsed < deathDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / deathDuration);
                float eased = 1f - Mathf.Pow(1f - normalized, 2f);

                visualRoot.localScale = Vector3.Lerp(startScale, endScale, eased);
                RestoreColors(1f - eased);
                yield return null;
            }

            visualRoot.localScale = endScale;
            RestoreColors(0f);
        }

        private void CacheOriginalColors()
        {
            originalColors = new Color[spriteRenderers.Length];

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    originalColors[i] = spriteRenderers[i].color;
            }
        }

        private void ApplyFlash(float strength)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = spriteRenderers[i];
                if (renderer == null)
                    continue;

                Color baseColor = originalColors[i];
                Color flashed = Color.Lerp(baseColor, hitFlashColor, strength);
                flashed.a = baseColor.a;
                renderer.color = flashed;
            }
        }

        private void RestoreColors(float alphaMultiplier)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = spriteRenderers[i];
                if (renderer == null)
                    continue;

                Color color = originalColors[i];
                color.a *= alphaMultiplier;
                renderer.color = color;
            }
        }
    }
}
