using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Meta
{
    public sealed class TerritoryLegacyTreeScreen : UIScreen
    {
        internal const string Id = "territory_legacy_tree";
        internal const string UnlockMessage = "Usa Renacer por primera vez en este territorio para desbloquear sus mejoras.";
        internal static bool HasFirstPrestige => TerritoryManager.Instance?.ActiveProgress?.Prestige?.PrestigeCount > 0;

        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text currencyText;
        [SerializeField] private Button backButton;

        [Header("Node List")]
        [SerializeField] private Transform nodeContent;
        [SerializeField] private TerritoryMetaNodeEntryUI nodeEntryPrefab;
        [SerializeField] private TMP_Text emptyText;

        [Header("Details")]
        [SerializeField] private TMP_Text nodeNameText;
        [SerializeField] private TMP_Text nodeDescriptionText;
        [SerializeField] private TMP_Text nodeEffectText;
        [SerializeField] private TMP_Text prerequisiteText;
        [SerializeField] private TMP_Text purchaseCostText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TMP_Text feedbackText;

        private TerritoryMetaNodeDefinition selectedNode;

        protected override void OnInitialize()
        {
            if (backButton != null) backButton.onClick.AddListener(HandleBack);
            if (purchaseButton != null) purchaseButton.onClick.AddListener(PurchaseSelected);
            EventBus.Subscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
            EventBus.Subscribe<TerritoryPrestigeCurrencyChangedEvent>(HandleCurrencyChanged);
            EventBus.Subscribe<TerritoryPrestigeCompletedEvent>(HandlePrestigeCompleted);
            EventBus.Subscribe<TerritoryMetaNodePurchasedEvent>(HandleNodePurchased);
        }

        protected override void OnOpen()
        {
            selectedNode = null;
            if (feedbackText != null) feedbackText.text = string.Empty;
        }

        protected override void OnRefresh()
        {
            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            TerritoryMetaTreeDefinition tree = territory != null ? territory.LegacyTree : null;
            TerritoryMetaProgressionSystem system = TerritoryMetaProgressionSystem.Instance;

            if (titleText != null) titleText.text = "Tecnologías";
            long currency = TerritoryManager.Instance?.ActiveProgress?.Prestige?.UnspentCurrency ?? 0L;
            if (currencyText != null) currencyText.text = $"Esencia: {ResourceAmountFormatter.FormatAmount(currency)}";

            bool unlocked = HasFirstPrestige;
            RebuildNodes(territory, unlocked ? tree : null, system);
            if (!unlocked)
            {
                selectedNode = null;
                RefreshDetails(territory, tree, system);
                if (nodeNameText != null) nodeNameText.text = "Mejoras bloqueadas";
                if (nodeDescriptionText != null) nodeDescriptionText.text = UnlockMessage;
                if (emptyText != null) emptyText.gameObject.SetActive(false);
                return;
            }
            RefreshDetails(territory, tree, system);
        }

        private void RebuildNodes(TerritoryDefinition territory, TerritoryMetaTreeDefinition tree, TerritoryMetaProgressionSystem system)
        {
            if (nodeContent == null)
                return;

            for (int i = nodeContent.childCount - 1; i >= 0; i--)
            {
                GameObject previous = nodeContent.GetChild(i).gameObject;
                previous.SetActive(false);
                Destroy(previous);
            }

            bool hasNodes = tree != null && tree.Nodes != null && tree.Nodes.Count > 0;
            if (emptyText != null) emptyText.gameObject.SetActive(!hasNodes);
            if (!hasNodes || system == null || territory == null || nodeEntryPrefab == null)
                return;

            for (int i = 0; i < tree.Nodes.Count; i++)
            {
                TerritoryMetaNodeDefinition node = tree.Nodes[i];
                if (node == null) continue;
                int level = system.GetNodeLevel(territory.TerritoryId, node.NodeId);
                TerritoryMetaNodeEntryUI entry = Instantiate(nodeEntryPrefab, nodeContent);
                entry.Bind(node, level, node.GetBatchCost(level, UpgradeBatch.Quantity), system.ArePrerequisitesMet(territory.TerritoryId, node), node == selectedNode, SelectNode);
            }
        }

        private void RefreshDetails(TerritoryDefinition territory, TerritoryMetaTreeDefinition tree, TerritoryMetaProgressionSystem system)
        {
            if (selectedNode == null || territory == null || tree == null || system == null)
            {
                if (nodeNameText != null) nodeNameText.text = "Elige una mejora";
                if (nodeDescriptionText != null) nodeDescriptionText.text = string.Empty;
                if (nodeEffectText != null) nodeEffectText.text = string.Empty;
                if (prerequisiteText != null) prerequisiteText.text = string.Empty;
                if (purchaseCostText != null) purchaseCostText.text = string.Empty;
                if (purchaseButton != null) purchaseButton.interactable = false;
                return;
            }

            int level = system.GetNodeLevel(territory.TerritoryId, selectedNode.NodeId);
            bool maxed = level >= selectedNode.MaxLevel;
            bool prerequisitesMet = system.ArePrerequisitesMet(territory.TerritoryId, selectedNode);
            int count = UpgradeBatch.Count(level, selectedNode.MaxLevel, UpgradeBatch.Quantity);
            long cost = selectedNode.GetBatchCost(level, count);
            long currency = TerritoryManager.Instance.ActiveProgress.Prestige.UnspentCurrency;

            if (nodeNameText != null) nodeNameText.text = $"{selectedNode.DisplayName}  Nv. {level}/{selectedNode.MaxLevel}";
            if (nodeDescriptionText != null) nodeDescriptionText.text = selectedNode.Description;
            if (nodeEffectText != null)
            {
                string current = FormatEffect(selectedNode, level);
                nodeEffectText.text = maxed ? $"Efecto final: {current}" :
                    $"Actual: {current}\nNv. {level + count}: {FormatEffect(selectedNode, level + count)}";
            }
            if (prerequisiteText != null) prerequisiteText.text = !prerequisitesMet ? "Completa las mejoras previas" :
                !maxed && currency < cost ? $"Te faltan {ResourceAmountFormatter.FormatAmount(cost - currency)} de esencia" : "Requisitos cumplidos";
            if (purchaseCostText != null) purchaseCostText.text = maxed ? "Nivel máximo" : $"x{count} · {ResourceAmountFormatter.FormatAmount(cost)} de esencia";
            if (purchaseButton != null) purchaseButton.interactable = !maxed && prerequisitesMet && currency >= cost;
        }

        private static string FormatEffect(TerritoryMetaNodeDefinition node, int level)
        {
            float change = (node.GetMultiplierAtLevel(level) - 1f) * 100f;
            return $"{change:+0.##;-0.##;0} %";
        }

        private void SelectNode(TerritoryMetaNodeDefinition node)
        {
            selectedNode = node;
            Refresh();
        }

        private void PurchaseSelected()
        {
            MetaPurchaseResult result = TerritoryMetaProgressionSystem.Instance != null
                ? TerritoryMetaProgressionSystem.Instance.PurchaseActiveNode(selectedNode, UpgradeBatch.Quantity)
                : MetaPurchaseResult.Failed("TerritoryMetaProgressionSystem is missing.");
            if (feedbackText != null) feedbackText.text = result.Message;
            Refresh();
        }

        private void HandleTerritoryChanged(TerritoryChangedEvent _) { selectedNode = null; Refresh(); }
        private void HandleCurrencyChanged(TerritoryPrestigeCurrencyChangedEvent _) => Refresh();
        private void HandlePrestigeCompleted(TerritoryPrestigeCompletedEvent _) => Refresh();
        private void HandleNodePurchased(TerritoryMetaNodePurchasedEvent _) => Refresh();

        private void HandleBack()
        {
            if (ScreenManager.Instance == null || !ScreenManager.Instance.Back())
                ScreenManager.Instance?.CloseCurrentScreen();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
            EventBus.Unsubscribe<TerritoryPrestigeCurrencyChangedEvent>(HandleCurrencyChanged);
            EventBus.Unsubscribe<TerritoryPrestigeCompletedEvent>(HandlePrestigeCompleted);
            EventBus.Unsubscribe<TerritoryMetaNodePurchasedEvent>(HandleNodePurchased);
        }
    }
}
