using IdleHeroFortress.Managers;
using UnityEngine;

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

            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
            {
                Debug.LogError("[HeroUpgradeSystem] SaveManager is not ready.");
                return;
            }

            if (SaveManager.Instance.CurrentSave.Gold < cost)
            {
                Debug.LogWarning($"[HeroUpgradeSystem] Not enough gold. Required: {cost}");
                return;
            }

            SaveManager.Instance.CurrentSave.Gold -= cost;
            hero.LevelUp();

            Debug.Log($"[HeroUpgradeSystem] Selected hero upgraded. Cost: {cost}");
        }
    }
}