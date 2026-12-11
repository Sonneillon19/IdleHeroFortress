using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroSkillComponent : MonoBehaviour
    {
        [SerializeField] private HeroUnit heroUnit;
        [SerializeField] private AutoTargetComponent autoTarget;

        private float skillTimer;
        private HealthComponent selfHealth;

        private void Awake()
        {
            if (heroUnit == null)
                heroUnit = GetComponent<HeroUnit>();

            if (autoTarget == null)
                autoTarget = GetComponent<AutoTargetComponent>();

            selfHealth = GetComponent<HealthComponent>();
        }

        private void Update()
        {
            if (heroUnit == null || heroUnit.Definition == null)
                return;

            float deltaTime = TimeManager.Instance != null ? TimeManager.Instance.DeltaTime : Time.deltaTime;
            skillTimer += deltaTime;

            if (skillTimer < heroUnit.Definition.SkillCooldown)
                return;

            skillTimer = 0f;
            UseSkill();
        }

        private void UseSkill()
        {
            HeroDefinition definition = heroUnit.Definition;

            switch (definition.SkillType)
            {
                case HeroSkillType.PowerStrike:
                    DamageCurrentTarget(definition.SkillPower, 1);
                    break;
                case HeroSkillType.QuickShot:
                    DamageCurrentTarget(definition.SkillPower, 2);
                    break;
                case HeroSkillType.Heal:
                    UseHeal(definition);
                    break;
            }

            EventBus.Publish(new SkillUsedEvent(definition.SkillType.ToString(), gameObject));
        }

        private void DamageCurrentTarget(int baseDamage, int hitCount)
        {
            HealthComponent target = autoTarget != null ? autoTarget.CurrentTarget : null;

            if (target == null || !target.IsAlive)
                return;

            int damage = EncounterCombatModifiers.ScaleOutgoingDamage(gameObject, baseDamage);

            selfHealth?.PlayAttackMotion(target.transform);
            for (int i = 0; i < hitCount && target.IsAlive; i++)
            {
                target.TakeDamage(new DamageInfo(
                    damage,
                    gameObject,
                    target.gameObject,
                    true
                ));
            }
        }

        private void UseHeal(HeroDefinition definition)
        {
            if (selfHealth != null && selfHealth.IsAlive)
            {
                selfHealth.PlayAttackMotion(null);
                selfHealth.Heal(definition.SkillPower);
            }
        }
    }
}
