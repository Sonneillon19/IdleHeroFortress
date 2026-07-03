using UnityEngine;
using IdleHeroFortress.Economy;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroUpgradeSystem : MonoBehaviour
    {
        [SerializeField] private HeroBoardManager boardManager;

        public void UpgradeSelectedHero()
        {
            if (HeroSelectionManager.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] HeroSelectionManager is missing.");
                return;
            }

            HeroUnit selectedHero =
                HeroSelectionManager.Instance.SelectedHero;

            if (selectedHero != null)
            {
                UpgradeHeroUnit(selectedHero);
                return;
            }

            HeroDefinition selectedDefinition =
                HeroSelectionManager.Instance.SelectedHeroDefinition;

            if (selectedDefinition != null)
            {
                UpgradeHeroDefinition(selectedDefinition);
                return;
            }

            Debug.LogWarning("[HeroUpgradeSystem] No hero selected.");
        }
        private void UpgradeHeroUnit(HeroUnit hero)
        {
            int cost = hero.CurrentUpgradeCost;

            if (GoldSystem.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] GoldSystem is not ready.");
                return;
            }

            if (!GoldSystem.Instance.TrySpendGold(cost))
            {
                Debug.LogWarning(
                    $"[HeroUpgradeSystem] Not enough gold. Required: {cost}"
                );
                return;
            }

            hero.LevelUp();

            Debug.Log(
                $"[HeroUpgradeSystem] Hero upgraded: {hero.HeroName}"
            );
        }

        private void UpgradeHeroDefinition(HeroDefinition definition)
        {
            if (SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogError("[HeroUpgradeSystem] SaveManager is not ready.");
                return;
            }

            HeroProgressData progress =
                SaveManager.Instance.CurrentSave
                    .GetOrCreateHeroProgress(definition.HeroId);

            int currentLevel = Mathf.Max(1, progress.Level);
            int cost = 25 * currentLevel;

            if (GoldSystem.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] GoldSystem is not ready.");
                return;
            }

            if (!GoldSystem.Instance.TrySpendGold(cost))
            {
                Debug.LogWarning(
                    $"[HeroUpgradeSystem] Not enough gold. Required: {cost}"
                );
                return;
            }

            progress.Level++;

            Debug.Log(
                $"[HeroUpgradeSystem] Collection hero upgraded: {definition.HeroName} Lv.{progress.Level}"
            );
        }
    }
}