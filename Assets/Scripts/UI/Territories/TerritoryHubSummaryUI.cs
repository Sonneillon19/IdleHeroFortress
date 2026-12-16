using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Territories
{
    public sealed class TerritoryHubSummaryUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text territoryNameText;
        [SerializeField] private TMP_Text currentWaveText;
        [SerializeField] private TMP_Text highestWaveText;
        [SerializeField] private Button travelButton;
        [SerializeField] private bool showQuickExpedition;
        [SerializeField] private string territorySelectionScreenId = "territory_selection";
        private QuickExpeditionView quickExpedition;

        private void Awake()
        {
            travelButton?.onClick.AddListener(OpenTerritorySelection);
            if (showQuickExpedition && travelButton != null && territoryNameText != null)
            {
                quickExpedition = gameObject.AddComponent<QuickExpeditionView>();
                quickExpedition.Initialize(travelButton, territoryNameText);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Subscribe<TerritoryProgressChangedEvent>(OnTerritoryProgressChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(OnTerritoryProgressChanged);
        }

        public void Refresh()
        {
            TerritoryManager manager = TerritoryManager.Instance;
            TerritoryProgressData progress = manager?.ActiveProgress;

            if (territoryNameText != null)
                territoryNameText.text = manager?.ActiveTerritory != null
                    ? manager.ActiveTerritory.DisplayName
                    : "No Territory";

            if (currentWaveText != null)
                currentWaveText.text = $"Current Wave: {(progress?.CurrentWave ?? 0):N0}";

            if (highestWaveText != null)
                highestWaveText.text = $"Highest Wave: {(progress?.HighestWaveReached ?? 0):N0}";

            if (travelButton != null)
                travelButton.interactable = manager != null && manager.IsReady;
            quickExpedition?.Refresh();
        }

        private void OpenTerritorySelection()
        {
            ScreenManager.Instance?.OpenScreen(territorySelectionScreenId);
        }

        private void OnTerritoryChanged(TerritoryChangedEvent eventData) => Refresh();
        private void OnTerritoryProgressChanged(TerritoryProgressChangedEvent eventData) => Refresh();
    }
}
