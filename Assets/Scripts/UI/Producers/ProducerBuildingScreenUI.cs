using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Formatting;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Producers
{
    /// <summary>
    /// Generic producer screen for buildings such as Mine, Forest, Farm, Quarry, etc.
    ///
    /// Data-driven rule: set Building Id in the inspector and the screen will build
    /// the list using ProducerDefinition assets from ProducerSystem.Database.
    /// </summary>
    public sealed class ProducerBuildingScreenUI : UIScreen
    {
        [Header("Building")]
        [SerializeField] private string buildingId = "mine";
        [SerializeField] private string buildingDisplayName = "Mine";

        [Header("Header UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text totalProductionText;
        [SerializeField] private TMP_Text statusText;

        [Header("Producer List")]
        [SerializeField] private Transform producerCardParent;
        [SerializeField] private ProducerCardUI producerCardPrefab;
        [SerializeField] private bool rebuildOnOpen = true;

        private readonly List<ProducerCardUI> cards = new();
        internal Button GetUpgradeButton(string producerId) =>
            cards.Find(card => card.ProducerId == producerId)?.UpgradeButton;

        protected override void OnOpen()
        {
            SubscribeEvents();

            if (rebuildOnOpen)
                RebuildCards();
        }

        protected override void OnClose()
        {
            UnsubscribeEvents();
        }

        protected override void OnRefresh()
        {
            RefreshHeader();
            RefreshCards();
        }

        public void RebuildCards()
        {
            ClearCards();

            if (producerCardParent == null || producerCardPrefab == null)
            {
                Debug.LogWarning("[ProducerBuildingScreenUI] Missing card parent or card prefab.");
                return;
            }

            if (ProducerSystem.Instance == null)
            {
                Debug.LogWarning("[ProducerBuildingScreenUI] ProducerSystem.Instance is missing.");
                return;
            }

            List<ProducerDefinition> producers = ProducerSystem.Instance.GetProducersByBuildingId(buildingId);

            foreach (ProducerDefinition producer in producers)
            {
                if (producer == null)
                    continue;

                ProducerCardUI card = Instantiate(producerCardPrefab, producerCardParent);
                card.Initialize(producer, HandleUpgradeClicked, HandleUnlockClicked);
                cards.Add(card);
            }

            Refresh();
        }

        public void RefreshCards()
        {
            foreach (ProducerCardUI card in cards)
            {
                if (card != null)
                    card.Refresh();
            }
        }

        private void RefreshHeader()
        {
            if (titleText != null)
                titleText.text = buildingDisplayName;

            float totalProduction = ProducerSystem.Instance != null
                ? ProducerSystem.Instance.GetTotalProductionPerSecondForBuilding(buildingId)
                : 0f;

            if (totalProductionText != null)
                totalProductionText.text = $"{ResourceAmountFormatter.FormatRate(totalProduction)} oro/s";

            if (statusText != null)
                statusText.text = cards.Count > 0 ? $"Producers: {cards.Count}" : "No producers configured.";
        }

        private void HandleUpgradeClicked(ProducerDefinition producer)
        {
            if (producer == null || ProducerSystem.Instance == null)
                return;

            ProducerSystem.Instance.TryUpgrade(producer.ProducerId, UpgradeBatch.Quantity);
            Refresh();
        }

        private void HandleUnlockClicked(ProducerDefinition producer)
        {
            if (producer == null || ProducerSystem.Instance == null)
                return;

            ProducerSystem.Instance.TryUnlock(producer.ProducerId);
            Refresh();
        }

        private void SubscribeEvents()
        {
            EventBus.Subscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
            EventBus.Subscribe<ProducerUnlockedEvent>(HandleProducerUnlocked);
            EventBus.Subscribe<ResourceChangedEvent>(HandleResourceChanged);
        }

        private void UnsubscribeEvents()
        {
            EventBus.Unsubscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
            EventBus.Unsubscribe<ProducerUnlockedEvent>(HandleProducerUnlocked);
            EventBus.Unsubscribe<ResourceChangedEvent>(HandleResourceChanged);
        }

        private void HandleProducerLevelChanged(ProducerLevelChangedEvent eventData)
        {
            if (eventData.BuildingId != buildingId)
                return;

            Refresh();
        }

        private void HandleProducerUnlocked(ProducerUnlockedEvent eventData)
        {
            if (eventData.BuildingId != buildingId)
                return;

            Refresh();
        }

        private void HandleResourceChanged(ResourceChangedEvent eventData)
        {
            Refresh();
        }

        private void ClearCards()
        {
            cards.Clear();

            if (producerCardParent == null)
                return;

            for (int i = producerCardParent.childCount - 1; i >= 0; i--)
            {
                Destroy(producerCardParent.GetChild(i).gameObject);
            }
        }
    }
}
