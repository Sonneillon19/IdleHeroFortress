using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Territories;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Presentation
{
    public sealed class TerritoryEnvironmentVisuals : MonoBehaviour
    {
        [SerializeField] private TerritoryDefinition territory;
        [SerializeField] private GameObject[] territoryVisuals;
        [SerializeField] private GameObject[] fallbackVisuals;

        private void OnEnable()
        {
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            ApplyTerritory(TerritoryManager.Instance?.ActiveTerritory?.TerritoryId);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);
        }

        private void OnTerritoryChanged(TerritoryChangedEvent change)
        {
            ApplyTerritory(change.NewTerritoryId);
        }

        private void ApplyTerritory(string activeTerritoryId)
        {
            bool useTerritoryVisuals = territory != null &&
                (string.IsNullOrEmpty(activeTerritoryId) || activeTerritoryId == territory.TerritoryId);

            SetVisible(territoryVisuals, useTerritoryVisuals);
            SetVisible(fallbackVisuals, !useTerritoryVisuals);
        }

        private static void SetVisible(GameObject[] visuals, bool visible)
        {
            if (visuals == null)
                return;

            foreach (GameObject visual in visuals)
                if (visual != null)
                    visual.SetActive(visible);
        }
    }
}
