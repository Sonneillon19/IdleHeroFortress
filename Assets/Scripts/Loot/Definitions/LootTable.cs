using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    [CreateAssetMenu(fileName = "LootTable", menuName = "Idle Hero Fortress/Loot/Loot Table")]
    public sealed class LootTable : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string tableId;
        [SerializeField] private string displayName;

        [Header("Resolution")]
        [SerializeField] private LootSelectionMode selectionMode = LootSelectionMode.WeightedExclusive;
        [Min(1)]
        [SerializeField] private int minimumRolls = 1;
        [Min(1)]
        [SerializeField] private int maximumRolls = 1;
        [SerializeField] private bool allowDuplicateResults = true;
        [SerializeField] private List<LootEntry> entries = new();

        public string TableId => tableId;
        public string DisplayName => displayName;
        public LootSelectionMode SelectionMode => selectionMode;
        public int MinimumRolls => Mathf.Max(1, minimumRolls);
        public int MaximumRolls => Mathf.Max(MinimumRolls, maximumRolls);
        public bool AllowDuplicateResults => allowDuplicateResults;
        public IReadOnlyList<LootEntry> Entries => entries;

        private void OnValidate()
        {
            tableId = tableId?.Trim();
            displayName = displayName?.Trim();
            minimumRolls = Mathf.Max(1, minimumRolls);
            maximumRolls = Mathf.Max(minimumRolls, maximumRolls);
            entries ??= new List<LootEntry>();
        }
    }
}
