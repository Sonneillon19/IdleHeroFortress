using System.Collections.Generic;

namespace IdleHeroFortress.Army
{
    public sealed class ArmyFormationData
    {
        private readonly List<ArmySlotData> slots = new();

        public string FormationId { get; }
        public IReadOnlyList<ArmySlotData> Slots => slots;

        public ArmyFormationData(string formationId, IEnumerable<ArmySlotData> formationSlots)
        {
            FormationId = string.IsNullOrWhiteSpace(formationId)
                ? "default_5"
                : formationId;

            if (formationSlots == null)
                return;

            foreach (ArmySlotData slot in formationSlots)
            {
                if (slot != null)
                    slots.Add(slot);
            }
        }
    }
}
