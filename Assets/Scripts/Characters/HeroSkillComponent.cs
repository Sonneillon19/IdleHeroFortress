using System.Collections.Generic;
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
            HeroUnit targetHero = FindLowestHealthAlly();

            if (targetHero == null)
                return;

            HealthComponent targetHealth =
                targetHero.GetComponent<HealthComponent>();

            if (targetHealth == null)
                return;

            targetHealth.Heal(definition.SkillPower);

            Debug.Log(
                $"[HeroSkill] {heroUnit.HeroName} healed {targetHero.HeroName} for {definition.SkillPower}"
            );
        }

        private HeroUnit FindLowestHealthAlly()
        {
            List<HeroUnit> heroes = HeroFinder.GetAllHeroes();

            HeroUnit lowestHero = null;
            float lowestHealthPercent = 1f;

            foreach (HeroUnit hero in heroes)
            {
                if (hero == null)
                    continue;

                HealthComponent health =
                    hero.GetComponent<HealthComponent>();

                if (health == null || !health.IsAlive)
                    continue;

                if (health.HealthPercentage >= 1f)
                    continue;

                if (health.HealthPercentage < lowestHealthPercent)
                {
                    lowestHealthPercent = health.HealthPercentage;
                    lowestHero = hero;
                }
            }

            return lowestHero;
        }
    }
}