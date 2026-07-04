using System;

namespace IdleHeroFortress.Army
{
    /// <summary>
    /// Domain model for one logical slot in the active army.
    /// It does not represent a GameObject or a visual board slot.
    /// </summary>
    [Serializable]
    public sealed class ArmySlot
    {
        public int SlotIndex { get; }
        public string HeroId { get; }
        public bool Locked { get; }
        public int Column { get; }
        public int Row { get; }

        public bool HasHero => !string.IsNullOrWhiteSpace(HeroId);

        public ArmySlot(int slotIndex, string heroId, bool locked, int column, int row)
        {
            SlotIndex = slotIndex;
            HeroId = heroId ?? string.Empty;
            Locked = locked;
            Column = column;
            Row = row;
        }

        public ArmySlot WithHero(string heroId)
        {
            return new ArmySlot(SlotIndex, heroId, Locked, Column, Row);
        }

        public ArmySlot WithoutHero()
        {
            return new ArmySlot(SlotIndex, string.Empty, Locked, Column, Row);
        }
    }
}
