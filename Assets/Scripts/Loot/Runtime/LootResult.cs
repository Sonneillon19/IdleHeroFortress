using System;

namespace IdleHeroFortress.Loot
{
    public sealed class LootResult
    {
        public LootDefinition Definition { get; }
        public int Amount { get; }
        public string SourceTableId { get; }
        public int RollIndex { get; }
        internal bool FirstVictory { get; }

        public LootType LootType => Definition != null ? Definition.LootType : LootType.None;
        public bool IsValid => Definition != null && Definition.IsValid && Amount > 0;

        public LootResult(LootDefinition definition, int amount, string sourceTableId, int rollIndex, bool firstVictory = false)
        {
            Definition = definition;
            Amount = Math.Max(0, amount);
            SourceTableId = sourceTableId;
            RollIndex = Math.Max(0, rollIndex);
            FirstVictory = firstVictory;
        }

        public override string ToString()
        {
            return IsValid
                ? $"{Definition.DisplayName} x{Amount} ({LootType})"
                : "Invalid LootResult";
        }
    }
}
