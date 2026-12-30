using IdleHeroFortress.Combat;
using IdleHeroFortress.Characters.Runtime;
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

        internal void ResetCooldown() => skillTimer = 0f;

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
            if (heroUnit == null || selfHealth == null || !selfHealth.IsAlive)
                return;

            HeroSkillStats skill = heroUnit.RuntimeSkill;
            if (skill.Type == HeroSkillType.None)
                return;

            float deltaTime = TimeManager.Instance != null ? TimeManager.Instance.DeltaTime : Time.deltaTime;
            skillTimer += deltaTime;

            if (skillTimer < skill.Cooldown)
                return;

            skillTimer = 0f;
            UseSkill(skill);
        }

        private void UseSkill(HeroSkillStats skill)
        {
            if (skill.DamageHits > 0)
                DamageCurrentTarget(skill.Power, skill.DamageHits);
            else if (skill.Type == HeroSkillType.Heal)
                UseHeal(skill.Healing);

            EventBus.Publish(new SkillUsedEvent(skill.Type.ToString(), gameObject));
        }

        private void DamageCurrentTarget(int baseDamage, int hitCount)
        {
            HealthComponent target = autoTarget != null ? autoTarget.CurrentTarget : null;

            if (target == null || !target.IsAlive)
                return;

            int damage = EncounterCombatModifiers.ScaleOutgoingDamage(gameObject, baseDamage);

            selfHealth?.PlayAttackMotion(target.transform);
            // Power is per activation. Distribute any remainder across the first hits.
            int perHit = damage / hitCount;
            int remainder = damage % hitCount;
            for (int i = 0; i < hitCount && target.IsAlive; i++)
            {
                int hitDamage = perHit + (i < remainder ? 1 : 0);
                if (hitDamage == 0) break;
                target.TakeDamage(new DamageInfo(
                    hitDamage,
                    gameObject,
                    target.gameObject,
                    true
                ));
            }
        }

        private void UseHeal(int amount)
        {
            if (selfHealth != null && selfHealth.IsAlive)
            {
                selfHealth.PlayAttackMotion(null);
                selfHealth.Heal(amount);
            }
        }
    }
}
