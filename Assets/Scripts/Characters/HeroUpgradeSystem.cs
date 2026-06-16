using UnityEngine;
using IdleHeroFortress.Economy;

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

            HeroUnit hero = HeroSelectionManager.Instance.SelectedHero;

            if (hero == null)
            {
                Debug.LogWarning("[HeroUpgradeSystem] No hero selected.");
                return;
            }

            int cost = hero.CurrentUpgradeCost;

            if (GoldSystem.Instance == null)
            {
                Debug.LogError("[HeroUpgradeSystem] GoldSystem is not ready.");
                return;
            }

            if (!GoldSystem.Instance.TrySpendGold(cost))
            {
                Debug.LogWarning($"[HeroUpgradeSystem] Not enough gold. Required: {cost}");
                return;
            }

            hero.LevelUp();

            Debug.Log($"[HeroUpgradeSystem] Selected hero upgraded. Cost: {cost}");
        }
    }
}