using System;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroSelectionManager : MonoBehaviour
    {
        public static HeroSelectionManager Instance { get; private set; }

        public HeroUnit SelectedHero { get; private set; }
        public HeroDefinition SelectedHeroDefinition { get; private set; }

        public event Action SelectionChanged;

        private void Awake()
        {
            Instance = this;
        }

        public void SelectHero(HeroUnit hero)
        {
            ClearVisualSelection();

            SelectedHero = hero;
            SelectedHeroDefinition = hero != null ? hero.Definition : null;

            if (SelectedHero != null)
            {
                SelectionIndicator current =
                    SelectedHero.GetComponent<SelectionIndicator>();

                if (current != null)
                {
                    current.SetSelected(true);
                }

                Debug.Log(
                    $"[HeroSelectionManager] Selected hero unit: {hero.HeroId} Lv. {hero.Level}"
                );
            }

            SelectionChanged?.Invoke();
        }

        public void SelectHeroDefinition(HeroDefinition definition)
        {
            ClearVisualSelection();

            SelectedHero = null;
            SelectedHeroDefinition = definition;

            if (definition != null)
            {
                Debug.Log(
                    $"[HeroSelectionManager] Selected hero definition: {definition.HeroId}"
                );
            }

            SelectionChanged?.Invoke();
        }

        public void ClearSelection()
        {
            ClearVisualSelection();

            SelectedHero = null;
            SelectedHeroDefinition = null;

            SelectionChanged?.Invoke();
        }

        private void ClearVisualSelection()
        {
            if (SelectedHero == null)
                return;

            SelectionIndicator previous =
                SelectedHero.GetComponent<SelectionIndicator>();

            if (previous != null)
            {
                previous.SetSelected(false);
            }
        }
    }
}
