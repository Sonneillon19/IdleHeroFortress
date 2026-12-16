using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression.Meta
{
    public static class TerritoryRuntimeModifierResolver
    {
        public static float Resolve(TerritoryDefinition territory, MetaModifierType modifierType, float baseMultiplier = 1f)
        {
            if (territory == null || territory.LegacyTree == null)
                return Mathf.Max(0f, baseMultiplier);

            TerritoryProgressData progress = TerritoryManager.Instance?.GetProgress(territory.TerritoryId);
            progress?.EnsureDefaults();
            return ResolveSnapshot(territory, progress, modifierType, baseMultiplier);
        }

        internal static float ResolveSnapshot(TerritoryDefinition territory, TerritoryProgressData progress,
            MetaModifierType modifierType, float baseMultiplier = 1f)
        {
            float result = Mathf.Max(0f, baseMultiplier);
            if (progress == null || territory == null || territory.LegacyTree == null)
                return result;

            TerritoryMetaTreeDefinition tree = territory.LegacyTree;
            for (int i = 0; i < tree.Nodes.Count; i++)
            {
                TerritoryMetaNodeDefinition node = tree.Nodes[i];
                if (node == null || node.ModifierType != modifierType)
                    continue;

                int level = GetLevel(progress, node.NodeId);
                if (level > 0)
                    result *= node.GetMultiplierAtLevel(level);
            }

            return Mathf.Max(0.01f, result);
        }

        public static float ResolveActive(MetaModifierType modifierType, float baseMultiplier = 1f)
        {
            return Resolve(TerritoryManager.Instance?.ActiveTerritory, modifierType, baseMultiplier);
        }

        private static int GetLevel(TerritoryProgressData progress, string nodeId)
        {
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
    }
}
