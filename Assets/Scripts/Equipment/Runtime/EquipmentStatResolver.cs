using System.Collections.Generic;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Runtime
{
    public static class EquipmentStatResolver
    {
        public static EquipmentStatTotals Resolve(string heroId)
        {
            return Resolve(heroId, SaveManager.Instance?.CurrentSave);
        }

        internal static EquipmentStatTotals Resolve(string heroId, SaveData save)
        {
            if (string.IsNullOrWhiteSpace(heroId) ||
                save == null ||
                EquipmentService.Instance == null ||
                EquipmentService.Instance.Database == null)
            {
                return EquipmentStatTotals.Empty;
            }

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

                foreach (EquipmentStatValue stat in definition.BaseStats)
                {
                    if (stat != null)
                        Add(stat.StatType, stat.Value * BaseStatMultiplier(instanceData), ref healthFlat, ref damageFlat, ref attackCooldownPercent, ref attackRangeFlat);
                }

                if (instanceData.Affixes != null)
                {
                    foreach (EquipmentAffixData affix in instanceData.Affixes)
                    {
                        if (affix != null && affix.IsValid)
                            Add(affix.StatType, affix.Value, ref healthFlat, ref damageFlat, ref attackCooldownPercent, ref attackRangeFlat);
                    }
                }
            }

            return new EquipmentStatTotals(healthFlat, damageFlat, attackCooldownPercent, attackRangeFlat);
        }


        internal static float BaseStatMultiplier(EquipmentInstanceData item)
        {
            if (item == null) return 1f;
            float bonusPerLevel = ForgeSystem.Instance != null && ForgeSystem.Instance.Settings != null
                ? ForgeSystem.Instance.Settings.BaseStatBonusPerLevel
                : 0.08f;
            int levelOffset = Mathf.Max(0, item.Level - 1);
            return (1f + bonusPerLevel * levelOffset) * item.FusionMultiplier;
        }

        private static void Add(
            EquipmentStatType type,
            float value,
            ref int healthFlat,
            ref int damageFlat,
            ref float attackCooldownPercent,
            ref float attackRangeFlat)
        {
            switch (type)
            {
                case EquipmentStatType.HealthFlat:
                    healthFlat += Mathf.RoundToInt(value);
                    break;
                case EquipmentStatType.DamageFlat:
                    damageFlat += Mathf.RoundToInt(value);
                    break;
                case EquipmentStatType.AttackCooldownPercent:
                    attackCooldownPercent += value;
                    break;
                case EquipmentStatType.AttackRangeFlat:
                    attackRangeFlat += value;
                    break;
            }
        }
    }
}
