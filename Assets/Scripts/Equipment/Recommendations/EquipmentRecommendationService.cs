using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Equipment.Recommendations
{
    /// <summary>
    /// Pure recommendation helpers. This service never mutates loadouts or save data.
    /// It compares candidates against the selected hero's currently equipped item.
    /// </summary>
    public static class EquipmentRecommendationService
    {
        public static int GetScore(
            EquipmentInstanceData item,
            EquipmentDefinition definition,
            InventoryService inventory)
        {
            return item != null && definition != null && inventory != null
                ? inventory.GetEquipmentScore(item, definition)
                : 0;
        }

        public static int GetDifference(
            EquipmentInstanceData candidate,
            EquipmentDefinition candidateDefinition,
            EquipmentInstanceData equipped,
            EquipmentDefinition equippedDefinition,
            InventoryService inventory)
        {
            return GetScore(candidate, candidateDefinition, inventory)
                   - GetScore(equipped, equippedDefinition, inventory);
        }

        public static Dictionary<EquipmentSlot, string> FindBestUpgradeInstanceIds(
            IReadOnlyList<EquipmentInstanceData> items,
            string heroId,
            EquipmentDatabase database,
            InventoryService inventory,
            EquipmentService equipment)
        {
            Dictionary<EquipmentSlot, Candidate> bestBySlot = new();
            if (items == null || database == null || inventory == null || equipment == null || string.IsNullOrWhiteSpace(heroId))
                return ToIdMap(bestBySlot);

            foreach (EquipmentInstanceData item in items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.InstanceId))
                    continue;

                EquipmentDefinition definition = database.GetById(item.DefinitionId);
                if (definition == null || definition.Slot == EquipmentSlot.None)
                    continue;

                EquipmentInstanceData equippedItem = equipment.GetEquippedItem(heroId, definition.Slot);
                if (equippedItem != null && equippedItem.InstanceId == item.InstanceId)
                    continue;

                EquipmentDefinition equippedDefinition = equippedItem != null
                    ? database.GetById(equippedItem.DefinitionId)
                    : null;

                int score = GetScore(item, definition, inventory);
                int difference = score - GetScore(equippedItem, equippedDefinition, inventory);
                if (difference <= 0)
                    continue;

                Candidate candidate = new(item.InstanceId, score, difference);
                if (!bestBySlot.TryGetValue(definition.Slot, out Candidate current) || IsBetter(candidate, current))
                    bestBySlot[definition.Slot] = candidate;
            }

            return ToIdMap(bestBySlot);
        }

        private static bool IsBetter(Candidate candidate, Candidate current)
        {
            int comparison = candidate.Difference.CompareTo(current.Difference);
            if (comparison != 0)
                return comparison > 0;

            comparison = candidate.Score.CompareTo(current.Score);
            if (comparison != 0)
                return comparison > 0;

            return string.Compare(candidate.InstanceId, current.InstanceId, StringComparison.Ordinal) < 0;
        }

        private static Dictionary<EquipmentSlot, string> ToIdMap(Dictionary<EquipmentSlot, Candidate> candidates)
        {
            Dictionary<EquipmentSlot, string> result = new();
            foreach (KeyValuePair<EquipmentSlot, Candidate> pair in candidates)
                result[pair.Key] = pair.Value.InstanceId;
            return result;
        }

        private readonly struct Candidate
        {
            public readonly string InstanceId;
            public readonly int Score;
            public readonly int Difference;

            public Candidate(string instanceId, int score, int difference)
            {
                InstanceId = instanceId;
                Score = score;
                Difference = difference;
            }
        }
    }
}
