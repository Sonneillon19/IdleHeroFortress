using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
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
        private TMP_Text prestigeSummary;

        private void Awake()
        {
            travelButton?.onClick.AddListener(OpenTerritorySelection);
            if (showQuickExpedition && travelButton != null && territoryNameText != null)
            {
                quickExpedition = gameObject.AddComponent<QuickExpeditionView>();
                quickExpedition.Initialize(travelButton, territoryNameText);
                if (highestWaveText != null)
                {
                    prestigeSummary = Instantiate(highestWaveText, transform);
                    prestigeSummary.name = "Renacer";
                    var rect = prestigeSummary.rectTransform;
                    rect.anchorMin = new Vector2(0f, 0.5f);
                    rect.anchorMax = new Vector2(1f, 0.5f);
                    rect.anchoredPosition = new Vector2(0f, -172f);
                    rect.sizeDelta = new Vector2(-112f, 138f);
                    prestigeSummary.enableAutoSizing = true;
                    prestigeSummary.fontSizeMin = 20f;
                    prestigeSummary.fontSizeMax = 29f;
                    prestigeSummary.raycastTarget = false;
                }
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Subscribe<TerritoryProgressChangedEvent>(OnTerritoryProgressChanged);
            EventBus.Subscribe<TerritoryPrestigeCompletedEvent>(OnPrestigeCompleted);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(OnTerritoryProgressChanged);
            EventBus.Unsubscribe<TerritoryPrestigeCompletedEvent>(OnPrestigeCompleted);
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
                currentWaveText.text = $"Oleada actual: {(progress?.CurrentWave ?? 0):N0}";

            if (highestWaveText != null)
                highestWaveText.text = $"Récord: {(progress?.HighestWaveReached ?? 0):N0}";

            if (prestigeSummary != null)
            {
                int count = progress?.Prestige?.PrestigeCount ?? 0;
                int total = SaveManager.Instance?.CurrentSave?.TotalPrestigeCount ?? 0;
                float hero = TerritoryPrestigeProgressData.HeroMultiplier(count) - 1f;
                float enemy = TerritoryPrestigeProgressData.EnemyMultiplier(count) - 1f;
                float production = TerritoryPrestigeProgressData.ProductionMultiplier(total) - 1f;
                prestigeSummary.text = $"<b>Renacer: {count:N0}</b> · Este territorio\n" +
                    $"Héroes: +{hero:P0} daño, vida y cura · Enemigos: +{enemy:P0} vida y daño\n" +
                    (count > 0 ? "Jefes: −20 % de vida tras el primer Renacer\n" : string.Empty) +
                    $"Mina: +{production:P0} producción · {total:N0} renacimientos en total";
            }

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
        private void OnPrestigeCompleted(TerritoryPrestigeCompletedEvent eventData) => Refresh();
    }
}
