using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Progression.Meta
{
    [CreateAssetMenu(fileName = "NewTerritoryMetaTree", menuName = "Idle Hero Fortress/Meta Progression/Territory Tree")]
    public sealed class TerritoryMetaTreeDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string TreeId;
        public string DisplayName = "Territory Legacy";
        [TextArea(2, 5)] public string Description;
        public Sprite Icon;

        [Header("Currency Presentation")]
        public string CurrencyDisplayName = "Legacy Essence";
        public Sprite CurrencyIcon;

        [Header("Nodes")]
        public List<TerritoryMetaNodeDefinition> Nodes = new();

        public TerritoryMetaNodeDefinition FindNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || Nodes == null)
                return null;

            for (int i = 0; i < Nodes.Count; i++)
            {
                TerritoryMetaNodeDefinition node = Nodes[i];
                if (node != null && string.Equals(node.NodeId, nodeId, System.StringComparison.Ordinal))
                    return node;
            }

            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            TreeId = TreeId?.Trim();
            Nodes ??= new List<TerritoryMetaNodeDefinition>();
        }
#endif
    }
}
