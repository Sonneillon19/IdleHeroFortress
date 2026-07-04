namespace IdleHeroFortress.Army
{
    public sealed class ArmySlotData
    {
        public int SlotIndex { get; }
        public string HeroId { get; }
        public int Column { get; }
        public int Row { get; }
        public bool HasHero => !string.IsNullOrWhiteSpace(HeroId);

        public ArmySlotData(int slotIndex, string heroId, int column, int row)
        {
            SlotIndex = slotIndex;
            HeroId = heroId;
            Column = column;
            Row = row;
        }
    }
}
