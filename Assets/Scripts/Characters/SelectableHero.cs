using UnityEngine;

namespace IdleHeroFortress.Characters
{
    [RequireComponent(typeof(HeroUnit))]
    public sealed class SelectableHero : MonoBehaviour
    {
        private HeroUnit heroUnit;

        private void Awake()
        {
            heroUnit = GetComponent<HeroUnit>();
        }

        private void OnMouseDown()
        {
            Debug.Log("[SelectableHero] Click detected.");

            if (HeroSelectionManager.Instance == null)
            {
                Debug.LogWarning("[SelectableHero] HeroSelectionManager is missing.");
                return;
            }

            HeroSelectionManager.Instance.SelectHero(heroUnit);
        }
    }
}