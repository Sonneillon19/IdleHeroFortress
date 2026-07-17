using System.Collections.Generic;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Runtime
{
    /// <summary>
    /// Resolves all currently equipped definitions into one immutable modifier snapshot.
    /// The resolver never mutates definitions, inventory data or hero progression.
    /// </summary>
    public static class EquipmentStatResolver
    {
        public static EquipmentStatTotals Resolve(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId) ||
                SaveManager.Instance == null ||
                SaveManager.Instance.CurrentSave == null ||
                EquipmentService.Instance == null ||
                EquipmentService.Instance.Database == null)
            {
                return EquipmentStatTotals.Empty;
            }

            SaveData save = SaveManager.Instance.CurrentSave;
            save.EnsureDefaults();

            HeroEquipmentData loadout = save.Equipment.GetHeroLoadout(heroId);
            if (loadout == null)
                return EquipmentStatTotals.Empty;

            int healthFlat = 0;
            int damageFlat = 0;
            float attackCooldownPercent = 0f;
            float attackRangeFlat = 0f;

            IReadOnlyList<EquippedEquipmentSlotData> slots = loadout.Slots;
            for (int index = 0; index < slots.Count; index++)
            {
                EquippedEquipmentSlotData slotData = slots[index];
                if (slotData == null || string.IsNullOrWhiteSpace(slotData.InstanceId))
                    continue;

                EquipmentInstanceData instanceData = save.Equipment.GetInstance(slotData.InstanceId);
                if (instanceData == null)
                    continue;

                EquipmentDefinition definition = EquipmentService.Instance.Database.GetById(instanceData.DefinitionId);
                if (definition == null || definition.Slot != slotData.Slot)
                    continue;

                IReadOnlyList<EquipmentStatValue> stats = definition.BaseStats;
                for (int statIndex = 0; statIndex < stats.Count; statIndex++)
                {
                    EquipmentStatValue stat = stats[statIndex];
                    if (stat == null)
                        continue;

                    switch (stat.StatType)
                    {
                        case EquipmentStatType.HealthFlat:
                            healthFlat += Mathf.RoundToInt(stat.Value);
                            break;

                        case EquipmentStatType.DamageFlat:
                            damageFlat += Mathf.RoundToInt(stat.Value);
                            break;

                        case EquipmentStatType.AttackCooldownPercent:
                            attackCooldownPercent += stat.Value;
                            break;

                        case EquipmentStatType.AttackRangeFlat:
                            attackRangeFlat += stat.Value;
                            break;
                    }
                }
            }

            return new EquipmentStatTotals(
                healthFlat,
                damageFlat,
                attackCooldownPercent,
                attackRangeFlat
            );
        }
    }
}
