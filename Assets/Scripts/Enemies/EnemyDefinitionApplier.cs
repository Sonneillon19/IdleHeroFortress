using IdleHeroFortress.Combat;
using IdleHeroFortress.UI;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    public sealed class EnemyDefinitionApplier : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private EnemyMovementComponent movementComponent;

        private MeshRenderer placeholderRenderer;
        private SpriteRenderer combatSpriteRenderer;
        private CombatAttackMotion attackMotion;

        public EnemyDefinition CurrentDefinition { get; private set; }

        private void Awake()
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();

            if (movementComponent == null)
                movementComponent = GetComponent<EnemyMovementComponent>();
        }

        public void Apply(EnemyDefinition definition)
        {
            if (definition == null || healthComponent == null)
                return;

            CurrentDefinition = definition;
            CombatStats stats = healthComponent.GetStats();

            stats.MaxHealth = definition.MaxHealth;
            stats.AttackDamage = definition.AttackDamage;
            stats.AttackRange = definition.AttackRange;
            stats.AttackCooldown = definition.AttackCooldown;
            stats.GoldReward = definition.GoldReward;

            healthComponent.ResetHealth();

            if (movementComponent != null)
                movementComponent.SetMoveSpeed(definition.MoveSpeed);

            ApplyVisual(definition);
        }

        private void ApplyVisual(EnemyDefinition definition)
        {
            if (definition.CombatSprite == null)
            {
                if (combatSpriteRenderer != null)
                {
                    combatSpriteRenderer.forceRenderingOff = true;
                    placeholderRenderer.forceRenderingOff = false;
                    attackMotion.enabled = false;
                    healthComponent.SetAttackMotion(null);
                }

                return;
            }

            if (combatSpriteRenderer == null)
            {
                placeholderRenderer = GetComponentInChildren<MeshRenderer>();
                if (placeholderRenderer == null)
                    return;

                GameObject visual = new("Combat Sprite") { layer = placeholderRenderer.gameObject.layer };
                visual.transform.SetParent(placeholderRenderer.transform, false);
                visual.AddComponent<BillboardUI>();
                combatSpriteRenderer = visual.AddComponent<SpriteRenderer>();
                attackMotion = visual.AddComponent<CombatAttackMotion>();
                GetComponent<CombatVisualFeedback>()?.RegisterSpriteRenderer(combatSpriteRenderer);
            }

            Bounds bounds = placeholderRenderer.localBounds;
            float height = bounds.size.y * (definition.IsBoss ? 1.55f : 1f);
            Sprite sprite = definition.CombatSprite;
            combatSpriteRenderer.transform.localPosition = new Vector3(
                bounds.center.x, bounds.min.y + height * 0.5f, bounds.center.z);
            combatSpriteRenderer.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            combatSpriteRenderer.sprite = sprite;
            attackMotion.Configure(definition.IsBoss ? AttackMotionStyle.Slam : AttackMotionStyle.Lunge);
            healthComponent.SetAttackMotion(attackMotion);
            // Health resets enable all renderers. The selected visual must survive those resets.
            combatSpriteRenderer.forceRenderingOff = false;
            placeholderRenderer.forceRenderingOff = true;
        }
    }
}
