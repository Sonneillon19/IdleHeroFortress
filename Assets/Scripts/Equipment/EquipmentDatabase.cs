using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment
{
    [CreateAssetMenu(
        fileName = "EquipmentDatabase",
        menuName = "Idle Hero Fortress/Equipment/Equipment Database")]
    public sealed class EquipmentDatabase : ScriptableObject
    {
        [SerializeField] private List<EquipmentDefinition> equipmentDefinitions = new();

        public IReadOnlyList<EquipmentDefinition> EquipmentDefinitions => equipmentDefinitions;

        public EquipmentDefinition GetById(string equipmentId)
        {
            if (string.IsNullOrWhiteSpace(equipmentId))
                return null;

            foreach (EquipmentDefinition definition in equipmentDefinitions)
            {
                if (definition != null && definition.EquipmentId == equipmentId)
                    return definition;
            }

            Debug.LogWarning($"[EquipmentDatabase] Equipment not found: {equipmentId}");
            return null;
        }

        public bool Contains(string equipmentId)
        {
            if (string.IsNullOrWhiteSpace(equipmentId))
                return false;

            foreach (EquipmentDefinition definition in equipmentDefinitions)
            {
                if (definition != null && definition.EquipmentId == equipmentId)
                    return true;
            }

            return false;
        }

        private void OnValidate()
        {
            equipmentDefinitions ??= new List<EquipmentDefinition>();

            HashSet<string> seenIds = new();
            foreach (EquipmentDefinition definition in equipmentDefinitions)
            {
                if (definition == null)
                    continue;

                string equipmentId = definition.EquipmentId;
                if (string.IsNullOrWhiteSpace(equipmentId))
                {
                    Debug.LogWarning(
                        $"[EquipmentDatabase] Definition '{definition.name}' has no EquipmentId.",
                        definition
                    );
                    continue;
                }

                if (!seenIds.Add(equipmentId))
                {
                    Debug.LogError(
                        $"[EquipmentDatabase] Duplicate EquipmentId detected: {equipmentId}",
                        this
                    );
                }
            }
        }
    }
}
