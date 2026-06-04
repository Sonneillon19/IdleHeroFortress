using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroSelectionManager : MonoBehaviour
    {
        public static HeroSelectionManager Instance { get; private set; }

        public HeroUnit SelectedHero { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void SelectHero(HeroUnit hero)
        {
            if (SelectedHero != null)
            {
                SelectionIndicator previous =
                    SelectedHero.GetComponent<SelectionIndicator>();

                if (previous != null)
                {
                    previous.SetSelected(false);
                }
            }

            SelectedHero = hero;

            if (SelectedHero != null)
            {
                SelectionIndicator current =
                    SelectedHero.GetComponent<SelectionIndicator>();

                if (current != null)
                {
                    current.SetSelected(true);
                }

                Debug.Log(
                    $"[HeroSelectionManager] Selected hero: {hero.HeroId} Lv. {hero.Level}"
                );
            }
        }

        public void ClearSelection()
        {
            SelectedHero = null;
        }
    }
}