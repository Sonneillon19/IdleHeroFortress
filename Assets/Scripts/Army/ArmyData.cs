using System;
using System.Collections.Generic;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Army
{
    /// <summary>
    /// Domain model for the active army. It is read-only from outside the Army module.
    /// All changes should go through ArmyManager.
    /// </summary>
    [Serializable]
    public sealed class ArmyData
    {
        private readonly List<ArmySlot> slots = new();

        public string FormationId { get; }
        public IReadOnlyList<ArmySlot> Slots => slots;

        public ArmyData(string formationId, IEnumerable<ArmySlot> armySlots)
        {
            FormationId = string.IsNullOrWhiteSpace(formationId)
                ? "default_5"
                : formationId;

            if (armySlots == null)
                return;

            foreach (ArmySlot slot in armySlots)
            {
                if (slot != null)
                    slots.Add(slot);
            }

            slots.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
        }

        public ArmySlot GetSlot(int slotIndex)
        {
            foreach (ArmySlot slot in slots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                    return slot;
            }

            return null;
        }

        public static ArmyData FromSaveData(ArmySaveData saveData)
        {
            if (saveData == null)
                return new ArmyData("default_5", Array.Empty<ArmySlot>());

            saveData.EnsureDefaults();

            List<ArmySlot> domainSlots = new();

            foreach (ArmySlotSaveData savedSlot in saveData.ActiveSlots)
            {
                if (savedSlot == null)
                    continue;

                domainSlots.Add(new ArmySlot(
                    savedSlot.SlotIndex,
                    savedSlot.HeroId,
                    savedSlot.Locked,
                    savedSlot.Column,
                    savedSlot.Row));
            }

            return new ArmyData(saveData.ActiveFormationId, domainSlots);
        }
    }
}
