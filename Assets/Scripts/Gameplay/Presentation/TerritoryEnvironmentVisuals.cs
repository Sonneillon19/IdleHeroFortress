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
        [SerializeField] private TerritoryDefinition alternateTerritory;
        [SerializeField] private LayerMaterial[] alternateLayers;

        [System.Serializable]
        private sealed class LayerMaterial
        {
            [SerializeField] private Renderer layer;
            [SerializeField] private Material alternate;
            private Material original;

            internal void Apply(bool useAlternate)
            {
                if (layer == null || alternate == null) return;
                if (original == null) original = layer.sharedMaterial;
                layer.sharedMaterial = useAlternate ? alternate : original;
            }
        }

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
            bool useAlternate = alternateTerritory != null && activeTerritoryId == alternateTerritory.TerritoryId;
            bool useTerritoryVisuals = useAlternate || territory != null &&
                (string.IsNullOrEmpty(activeTerritoryId) || activeTerritoryId == territory.TerritoryId);

            if (alternateLayers != null)
                foreach (var layer in alternateLayers)
                    layer.Apply(useAlternate);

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
