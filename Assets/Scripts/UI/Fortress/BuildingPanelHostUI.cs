using IdleHeroFortress.Fortress;
using UnityEngine;

namespace IdleHeroFortress.UI.Fortress
{
    /// <summary>
    /// Temporary host for building previews and coming-soon content.
    ///
    /// In later sprints this can evolve into a richer module host, but for now
    /// it keeps FortressHubScreen independent from specific future buildings.
    /// </summary>
    public sealed class BuildingPanelHostUI : MonoBehaviour
    {
        [SerializeField] private PlaceholderBuildingPanelUI placeholderPanel;

        public void ShowPlaceholder(BuildingDefinition definition)
        {
            if (placeholderPanel == null)
                return;

            placeholderPanel.Show(definition);
        }

        public void HideAll()
        {
            if (placeholderPanel != null)
                placeholderPanel.Hide();
        }
    }
}
