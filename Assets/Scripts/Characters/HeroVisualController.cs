using UnityEngine;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Gameplay.Presentation;
using IdleHeroFortress.UI;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroVisualController : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        private SpriteRenderer combatSpriteRenderer;
        private CombatAttackMotion attackMotion;
        private HealthComponent health;
        private float walkPhase;

        private void LateUpdate()
        {
            if (attackMotion == null || !attackMotion.gameObject.activeInHierarchy)
                return;

            ExpeditionPresentationController expedition = ExpeditionPresentationController.Instance;
            if (health != null && health.IsAlive && expedition != null && expedition.IsTransitioning)
                attackMotion.Walk(expedition.TransitionProgress, walkPhase, expedition.IsRetreating);
            else
                attackMotion.StopWalking();
        }

        private void OnDisable()
        {
            if (attackMotion != null)
                attackMotion.StopWalking();
        }

        public void ApplyDefinition(HeroDefinition definition)
        {
            if (definition == null)
                return;

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer == null)
                return;

            if (definition.CombatSprite != null)
            {
                ApplyCombatSprite(definition);
                return;
            }

            if (combatSpriteRenderer != null)
            {
                attackMotion.StopWalking();
                combatSpriteRenderer.gameObject.SetActive(false);
                targetRenderer.forceRenderingOff = false;
                targetRenderer.enabled = true;
            }

            if (definition.HeroMaterial != null)
            {
                targetRenderer.material = definition.HeroMaterial;
            }
        }

        private void ApplyCombatSprite(HeroDefinition definition)
        {
            if (combatSpriteRenderer == null)
            {
                GameObject visual = new("Combat Sprite") { layer = targetRenderer.gameObject.layer };
                visual.transform.SetParent(transform, false);
                combatSpriteRenderer = visual.AddComponent<SpriteRenderer>();
                visual.AddComponent<BillboardUI>();
                attackMotion = visual.AddComponent<CombatAttackMotion>();
                health = GetComponent<HealthComponent>();
                health?.SetAttackMotion(attackMotion);
            }

            Sprite sprite = definition.CombatSprite;
            Bounds originalBounds = targetRenderer.bounds;
            Transform visualTransform = combatSpriteRenderer.transform;
            visualTransform.position = originalBounds.center;
            float localHeight = transform.InverseTransformVector(Vector3.up * originalBounds.size.y).magnitude;
            visualTransform.localScale = Vector3.one * (localHeight / sprite.bounds.size.y);
            combatSpriteRenderer.sprite = sprite;
            combatSpriteRenderer.color = definition.VisualTint;
            AttackMotionStyle style = definition.Role switch
            {
                HeroRole.DPS => AttackMotionStyle.HeroShot,
                HeroRole.Support => AttackMotionStyle.HeroCast,
                _ => AttackMotionStyle.HeroCharge
            };
            walkPhase = (int)definition.Role * 0.85f;
            attackMotion.Configure(style);
            combatSpriteRenderer.gameObject.SetActive(true);
            // A new encounter resets health and re-enables all child renderers.
            targetRenderer.forceRenderingOff = true;
            targetRenderer.enabled = false;
        }
    }
}
