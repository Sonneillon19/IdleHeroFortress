using System;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Runtime
{
    /// <summary>
    /// Runtime representation of one unique equipment item owned by the player.
    /// ScriptableObject references are resolved through EquipmentDatabase and are never persisted.
    /// </summary>
    public sealed class EquipmentInstance
    {
        public string InstanceId { get; }
        public string DefinitionId { get; }
        public int Level { get; }
        public EquipmentRarity Rarity { get; }
        public bool IsLocked { get; }

        public EquipmentInstance(
            string instanceId,
            string definitionId,
            int level,
            EquipmentRarity rarity,
            bool isLocked
        )
        {
            InstanceId = instanceId?.Trim();
            DefinitionId = definitionId?.Trim();
            Level = Mathf.Max(1, level);
            Rarity = rarity;
            IsLocked = isLocked;
        }

        public static EquipmentInstance CreateNew(EquipmentDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (string.IsNullOrWhiteSpace(definition.EquipmentId))
                throw new InvalidOperationException("EquipmentDefinition must have a valid EquipmentId.");

            return new EquipmentInstance(
                Guid.NewGuid().ToString("N"),
                definition.EquipmentId,
                1,
                definition.BaseRarity,
                false
            );
        }

        public EquipmentInstanceData ToSaveData()
        {
            return new EquipmentInstanceData
            {
                InstanceId = InstanceId,
                DefinitionId = DefinitionId,
                Level = Level,
                Rarity = Rarity,
                IsLocked = IsLocked
            };
        }

        public static EquipmentInstance FromSaveData(EquipmentInstanceData data)
        {
            if (data == null || !data.IsValid)
                return null;

            return new EquipmentInstance(
                data.InstanceId,
                data.DefinitionId,
                data.Level,
                data.Rarity,
                data.IsLocked
            );
        }
    }
}
