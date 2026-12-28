using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroUpgradeSystem : MonoBehaviour
    {
        [SerializeField] private HeroBoardManager boardManager;

        // Compatibility entry point for the upgrade button in SelectedHeroPanel.
        public void UpgradeSelectedHero()
        {
            if (HeroSelectionManager.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] HeroSelectionManager is missing.");
                return;
            }

            HeroDefinition selectedDefinition =
                HeroSelectionManager.Instance.SelectedHeroDefinition;

            if (selectedDefinition == null &&
                HeroSelectionManager.Instance.SelectedHero != null)
            {
                selectedDefinition = HeroSelectionManager.Instance.SelectedHero.Definition;
            }

            if (selectedDefinition == null)
            {
                Debug.LogWarning("[HeroUpgradeSystem] No hero selected.");
                return;
            }

            TryUpgradeHero(selectedDefinition);
        }

        public bool TryUpgradeHero(HeroDefinition definition, int quantity = 1)
        {
            return definition != null && TryUpgradeHero(definition.HeroId, definition.HeroName, quantity);
        }

        public bool TryUpgradeHero(string heroId)
        {
            return TryUpgradeHero(heroId, heroId, 1);
        }

        private bool TryUpgradeHero(string heroId, string displayName, int quantity)
        {
            if (string.IsNullOrWhiteSpace(heroId))
            {
                Debug.LogWarning("[HeroUpgradeSystem] HeroId is empty.");
                return false;
            }

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogError("[HeroUpgradeSystem] SaveManager is not ready.");
                return false;
            }

            if (!SaveManager.Instance.CurrentSave.UnlockedHeroes.Contains(heroId))
                return false;

            HeroProgressData progress = SaveManager.Instance.CurrentSave
                .GetOrCreateHeroProgress(heroId);

            if (progress == null)
                return false;

            int previousLevel = Mathf.Max(1, progress.Level);
            int count = UpgradeBatch.Count(previousLevel, UpgradeBatch.MaxCharacterLevel, quantity);
            if (count == 0) return false;
            long upgradeCost = HeroRuntimeStatsCalculator.GetBatchCost(previousLevel, count);

            if (GoldSystem.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] GoldSystem is not ready.");
                return false;
            }

            if (upgradeCost > int.MaxValue || !GoldSystem.Instance.TrySpendGold((int)upgradeCost))
            {
                Debug.LogWarning(
                    $"[HeroUpgradeSystem] Not enough gold. Required: {upgradeCost}"
                );
                return false;
            }

            progress.Level = previousLevel + count;
            SaveManager.Instance.Save();

            EventBus.Publish(new HeroLevelChangedEvent(
                heroId,
                previousLevel,
                progress.Level,
                HeroProgressChangeReason.Upgrade
            ));

            Debug.Log(
                $"[HeroUpgradeSystem] Hero upgraded: {displayName} Lv.{progress.Level}"
            );

            return true;
        }
    }
}
