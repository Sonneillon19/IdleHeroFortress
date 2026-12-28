using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression.Meta
{
    public sealed class TerritoryMetaProgressionSystem : MonoBehaviour
    {
        public static TerritoryMetaProgressionSystem Instance { get; private set; }

        [Header("Diagnostics")]
        [SerializeField] private bool logPurchases = true;
        [SerializeField] private HeroStateRefreshService heroStateRefreshService;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public int GetNodeLevel(string territoryId, string nodeId)
        {
            TerritoryProgressData progress = TerritoryManager.Instance?.GetProgress(territoryId);
            progress?.EnsureDefaults();

            if (progress?.Prestige?.Upgrades == null)
                return 0;

            for (int i = 0; i < progress.Prestige.Upgrades.Count; i++)
            {
                TerritoryPrestigeUpgradeProgressData item = progress.Prestige.Upgrades[i];
                if (item != null && string.Equals(item.UpgradeId, nodeId, System.StringComparison.Ordinal))
                    return Mathf.Max(0, item.Level);
            }

            return 0;
        }

        public bool ArePrerequisitesMet(string territoryId, TerritoryMetaNodeDefinition node)
        {
            if (node == null || node.Prerequisites == null)
                return true;

            for (int i = 0; i < node.Prerequisites.Count; i++)
            {
                MetaNodePrerequisite prerequisite = node.Prerequisites[i];
                if (prerequisite?.RequiredNode == null)
                    continue;

                int requiredLevel = Mathf.Max(1, prerequisite.RequiredLevel);
                if (GetNodeLevel(territoryId, prerequisite.RequiredNode.NodeId) < requiredLevel)
                    return false;
            }

            return true;
        }

        public MetaPurchaseResult PurchaseActiveNode(TerritoryMetaNodeDefinition node, int quantity = 1)
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryDefinition territory = territoryManager?.ActiveTerritory;
            TerritoryProgressData progress = territoryManager?.ActiveProgress;

            if (territory == null || progress == null)
                return MetaPurchaseResult.Failed("No active territory is available.");

            TerritoryMetaTreeDefinition tree = territory.LegacyTree;
            if (tree == null)
                return MetaPurchaseResult.Failed("The active territory has no Legacy Tree assigned.", territory.TerritoryId);

            if (node == null || tree.FindNode(node.NodeId) == null)
                return MetaPurchaseResult.Failed("The selected node does not belong to this territory tree.", territory.TerritoryId);

            progress.EnsureDefaults();
            if (progress.Prestige.PrestigeCount == 0)
                return MetaPurchaseResult.Failed("Usa Renacer por primera vez para desbloquear las mejoras.", territory.TerritoryId);

            int currentLevel = GetNodeLevel(territory.TerritoryId, node.NodeId);
            if (currentLevel >= node.MaxLevel)
                return MetaPurchaseResult.Failed("This node is already at maximum level.", territory.TerritoryId, node.NodeId);

            if (!ArePrerequisitesMet(territory.TerritoryId, node))
                return MetaPurchaseResult.Failed("The node prerequisites have not been completed.", territory.TerritoryId, node.NodeId);

            int count = UpgradeBatch.Count(currentLevel, node.MaxLevel, quantity);
            if (count == 0) return MetaPurchaseResult.Failed("Cantidad inválida.");
            long cost = node.GetBatchCost(currentLevel, count);
            if (progress.Prestige.UnspentCurrency < cost)
                return MetaPurchaseResult.Failed($"Not enough {tree.CurrencyDisplayName}.", territory.TerritoryId, node.NodeId);

            long previousCurrency = progress.Prestige.UnspentCurrency;
            progress.Prestige.UnspentCurrency -= cost;
            TerritoryPrestigeUpgradeProgressData nodeProgress = GetOrCreateNodeProgress(progress, node.NodeId);
            nodeProgress.Level = currentLevel + count;

            territoryManager.PersistActiveProgress(saveToDisk: false);
            SaveManager.Instance?.TrySave();

            EventBus.Publish(new TerritoryPrestigeCurrencyChangedEvent(
                territory.TerritoryId,
                previousCurrency,
                progress.Prestige.UnspentCurrency));
            EventBus.Publish(new TerritoryMetaNodePurchasedEvent(
                territory.TerritoryId,
                node.NodeId,
                currentLevel,
                nodeProgress.Level,
                cost));
            EventBus.Publish(new MetaModifiersChangedEvent(territory.TerritoryId));

            ResolveHeroRefreshService()?.RequestFullRefresh($"Territory node purchased: {node.NodeId}");

            string message = $"{node.DisplayName} · Nivel {nodeProgress.Level}";
            if (logPurchases)
                Debug.Log($"[TerritoryMetaProgressionSystem] {message} Cost={cost:N0}.", this);

            return MetaPurchaseResult.Completed(
                territory.TerritoryId,
                node.NodeId,
                nodeProgress.Level,
                cost,
                message);
        }

        private static TerritoryPrestigeUpgradeProgressData GetOrCreateNodeProgress(
            TerritoryProgressData progress,
            string nodeId)
        {
            for (int i = 0; i < progress.Prestige.Upgrades.Count; i++)
            {
                TerritoryPrestigeUpgradeProgressData item = progress.Prestige.Upgrades[i];
                if (item != null && string.Equals(item.UpgradeId, nodeId, System.StringComparison.Ordinal))
                    return item;
            }

            TerritoryPrestigeUpgradeProgressData created = new()
            {
                UpgradeId = nodeId,
                Level = 0
            };
            progress.Prestige.Upgrades.Add(created);
            return created;
        }

        private HeroStateRefreshService ResolveHeroRefreshService()
        {
            if (heroStateRefreshService == null)
                heroStateRefreshService = FindFirstObjectByType<HeroStateRefreshService>();
            return heroStateRefreshService;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
