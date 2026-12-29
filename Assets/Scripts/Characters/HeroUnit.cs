using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroUnit : MonoBehaviour
    {
        [Header("Definition")]
        [SerializeField] private HeroDefinition heroDefinition;

        [Header("Progression")]
        [SerializeField] private int level = 1;

        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;

        public HeroDefinition Definition => heroDefinition;
        public string HeroId => heroDefinition != null ? heroDefinition.HeroId : "undefined";
        public string HeroName => heroDefinition != null ? heroDefinition.HeroName : "Unknown Hero";
        public int Level => level;
        public HeroRuntimeStats RuntimeStats { get; private set; }
        public HeroSkillStats RuntimeSkill { get; private set; }
        public int CurrentUpgradeCost => RuntimeStats.UpgradeCost > 0
            ? RuntimeStats.UpgradeCost
            : HeroRuntimeStatsCalculator.CalculateUpgradeCost(heroDefinition, level);

        private void Awake()
        {
            if (healthComponent == null)
                healthComponent = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Subscribe<HeroEquipmentChangedEvent>(HandleHeroEquipmentChanged);
            EventBus.Subscribe<HeroStateChangedEvent>(HandleHeroStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Unsubscribe<HeroEquipmentChangedEvent>(HandleHeroEquipmentChanged);
            EventBus.Unsubscribe<HeroStateChangedEvent>(HandleHeroStateChanged);
        }

        public void Initialize(HeroDefinition definition)
        {
            heroDefinition = definition;
            LoadProgress();
            RefreshRuntimeState(false);
        }

        // Compatibility method. New upgrades should go through HeroUpgradeSystem.
        public void LevelUp()
        {
            if (level >= Progression.UpgradeBatch.MaxCharacterLevel) return;
            int previousLevel = level;
            level++;
            SaveProgress();
            RefreshRuntimeState(true);

            EventBus.Publish(new HeroLevelChangedEvent(
                HeroId,
                previousLevel,
                level,
                HeroProgressChangeReason.Upgrade
            ));
        }

        public void RefreshRuntimeState(bool preserveHealthRatio = true)
        {
            if (heroDefinition == null || healthComponent == null)
                return;

            RuntimeStats = HeroRuntimeStatsCalculator.Calculate(
                heroDefinition,
                level,
                HeroId
            );
            int rank = SaveManager.Instance?.CurrentSave?.GetHeroProgress(HeroId)?.SkillRank ?? 1;
            int cycles = IdleHeroFortress.Progression.Territories.TerritoryManager.Instance?.ActiveProgress?.Prestige?.PrestigeCount ?? 0;
            RuntimeSkill = HeroSkillStats.Calculate(heroDefinition, level, rank, TerritoryPrestigeProgressData.HeroMultiplier(cycles));

            CombatStats combatStats = healthComponent.GetStats();

            if (combatStats == null)
                return;

            combatStats.AttackDamage = RuntimeStats.AttackDamage;
            combatStats.AttackCooldown = RuntimeStats.AttackCooldown;
            combatStats.AttackRange = RuntimeStats.AttackRange;

            healthComponent.ApplyMaxHealth(
                RuntimeStats.MaxHealth,
                preserveHealthRatio
            );
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent eventData)
        {
            if (heroDefinition == null ||
                !string.Equals(eventData.HeroId, HeroId, System.StringComparison.Ordinal))
                return;

            level = Mathf.Max(1, eventData.NewLevel);
            RefreshRuntimeState(true);

            Debug.Log(
                $"[HeroUnit] Runtime synchronized: {HeroName} Lv.{level} ({eventData.Reason})",
                this
            );
        }

        private void HandleHeroEquipmentChanged(HeroEquipmentChangedEvent eventData)
        {
            if (heroDefinition == null ||
                !string.Equals(eventData.HeroId, HeroId, System.StringComparison.Ordinal))
                return;

            RefreshRuntimeState(true);

            Debug.Log(
                $"[HeroUnit] Equipment synchronized: {HeroName} | " +
                $"HP={RuntimeStats.MaxHealth}, DMG={RuntimeStats.AttackDamage}, " +
                $"Cooldown={RuntimeStats.AttackCooldown:0.###}, Range={RuntimeStats.AttackRange:0.###} " +
                $"({eventData.Reason})",
                this
            );
        }


        private void HandleHeroStateChanged(HeroStateChangedEvent eventData)
        {
            if (heroDefinition == null)
                return;

            if (!eventData.AffectsAllHeroes &&
                !string.Equals(eventData.HeroId, HeroId, System.StringComparison.Ordinal))
                return;

            RefreshRuntimeState(true);
        }

        private void LoadProgress()
        {
            if (heroDefinition == null)
                return;

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
            {
                level = 1;
                return;
            }

            HeroProgressData progress = SaveManager.Instance.CurrentSave
                .GetOrCreateHeroProgress(heroDefinition.HeroId);

            level = progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void SaveProgress()
        {
            if (heroDefinition == null ||
                SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null)
                return;

            HeroProgressData progress = SaveManager.Instance.CurrentSave
                .GetOrCreateHeroProgress(heroDefinition.HeroId);

            if (progress != null)
                progress.Level = level;

            SaveManager.Instance.Save();
        }
    }
}
