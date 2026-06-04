using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroSkillComponent : MonoBehaviour
    {
        [SerializeField] private HeroUnit heroUnit;
        [SerializeField] private AutoTargetComponent autoTarget;

        private float skillTimer;

        private void Awake()
        {
            if (heroUnit == null)
            {
                heroUnit = GetComponent<HeroUnit>();
            }

            if (autoTarget == null)
            {
                autoTarget = GetComponent<AutoTargetComponent>();
            }
        }

        private void Update()
        {
            if (heroUnit == null || heroUnit.Definition == null)
                return;

            float deltaTime = TimeManager.Instance != null
                ? TimeManager.Instance.DeltaTime
                : Time.deltaTime;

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
                    UsePowerStrike(definition);
                    break;

                case HeroSkillType.QuickShot:
                    UseQuickShot(definition);
                    break;

                case HeroSkillType.Heal:
                    UseHeal(definition);
                    break;
            }

            EventBus.Publish(
                new SkillUsedEvent(
                    definition.SkillType.ToString(),
                    gameObject
                )
            );
        }

        private void UsePowerStrike(HeroDefinition definition)
        {
            HealthComponent target = autoTarget.CurrentTarget;

            if (target == null || !target.IsAlive)
                return;

            DamageInfo damageInfo = new DamageInfo(
                definition.SkillPower,
                gameObject,
                target.gameObject,
                true
            );

            target.TakeDamage(damageInfo);

            Debug.Log($"[HeroSkill] {heroUnit.HeroName} used Power Strike.");
        }

        private void UseQuickShot(HeroDefinition definition)
        {
            HealthComponent target = autoTarget.CurrentTarget;

            if (target == null || !target.IsAlive)
                return;

            for (int i = 0; i < 2; i++)
            {
                DamageInfo damageInfo = new DamageInfo(
                    definition.SkillPower,
                    gameObject,
                    target.gameObject,
                    true
                );

                target.TakeDamage(damageInfo);
            }

            Debug.Log($"[HeroSkill] {heroUnit.HeroName} used Quick Shot.");
        }

        private void UseHeal(HeroDefinition definition)
        {
            HealthComponent selfHealth = GetComponent<HealthComponent>();

            if (selfHealth == null || !selfHealth.IsAlive)
                return;

            selfHealth.Heal(definition.SkillPower);

            Debug.Log($"[HeroSkill] {heroUnit.HeroName} used Heal.");
        }
    }
}