using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class EquipmentSaveData
    {
        public List<EquipmentInstanceData> Inventory = new();
        public List<HeroEquipmentData> HeroLoadouts = new();
        [NonSerialized] private string activeTerritory;

        internal void SetActiveTerritory(string territoryId)
        {
            if (string.IsNullOrWhiteSpace(territoryId) || activeTerritory == territoryId) return;
            activeTerritory = territoryId;
            // Old saves had one global loadout. Keep it in the territory where it was used.
            if (HeroLoadouts == null) return;
            foreach (var loadout in HeroLoadouts)
                if (loadout != null && loadout.HeroId != PlayerProfileData.EquipmentOwner &&
                    string.IsNullOrEmpty(loadout.TerritoryId))
                    loadout.TerritoryId = territoryId;
        }

        internal string ScopeFor(string heroId) =>
            heroId == PlayerProfileData.EquipmentOwner ? string.Empty : activeTerritory ?? string.Empty;

        public void EnsureDefaults()
        {
            Inventory ??= new List<EquipmentInstanceData>();
            HeroLoadouts ??= new List<HeroEquipmentData>();

            SanitizeInventory();
            SanitizeLoadouts();
        }

        public EquipmentInstanceData GetInstance(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
                return null;

            EnsureDefaults();

            return FindInstanceWithoutEnsuring(instanceId);
        }

        internal bool ContainsInventoryInstance(string instanceId)
        {
            return FindInstanceWithoutEnsuring(instanceId) != null;
        }

        private EquipmentInstanceData FindInstanceWithoutEnsuring(string instanceId)
        {
            if (Inventory == null)
                return null;

            foreach (EquipmentInstanceData item in Inventory)
            {
                if (item != null && item.InstanceId == instanceId)
                    return item;
            }

            return null;
        }

        public HeroEquipmentData GetHeroLoadout(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            EnsureDefaults();

            foreach (HeroEquipmentData loadout in HeroLoadouts)
            {
                if (loadout != null && loadout.HeroId == heroId && loadout.TerritoryId == ScopeFor(heroId))
                    return loadout;
            }

            return null;
        }

        public HeroEquipmentData GetOrCreateHeroLoadout(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            HeroEquipmentData existing = GetHeroLoadout(heroId);
            if (existing != null)
                return existing;

            HeroEquipmentData created = new HeroEquipmentData
            {
                HeroId = heroId.Trim(),
                TerritoryId = ScopeFor(heroId)
            };
            created.EnsureDefaults();
            HeroLoadouts.Add(created);
            return created;
        }

        public bool IsEquipped(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
                return false;

            EnsureDefaults();

            foreach (HeroEquipmentData loadout in HeroLoadouts)
            {
                if (loadout != null && loadout.ContainsInstance(instanceId))
                    return true;
            }

            return false;
        }

        private void SanitizeInventory()
        {
            HashSet<string> seenInstanceIds = new();

            for (int index = Inventory.Count - 1; index >= 0; index--)
            {
                EquipmentInstanceData item = Inventory[index];
                if (item == null || !item.IsValid || !seenInstanceIds.Add(item.InstanceId))
                {
                    Inventory.RemoveAt(index);
                    continue;
                }

                item.EnsureDefaults();
            }
        }

        private void SanitizeLoadouts()
        {
            HashSet<(string, string)> seenHeroes = new();
            Dictionary<string, HashSet<string>> equippedByTerritory = new();

            for (int index = HeroLoadouts.Count - 1; index >= 0; index--)
            {
                HeroEquipmentData loadout = HeroLoadouts[index];
                if (loadout == null || string.IsNullOrWhiteSpace(loadout.HeroId))
                {
                    HeroLoadouts.RemoveAt(index);
                    continue;
                }

                loadout.HeroId = loadout.HeroId.Trim();
                loadout.TerritoryId ??= string.Empty;
                if (!seenHeroes.Add((loadout.TerritoryId, loadout.HeroId)))
                {
                    HeroLoadouts.RemoveAt(index);
                    continue;
                }

                loadout.EnsureDefaults();
                if (!equippedByTerritory.TryGetValue(loadout.TerritoryId, out var equipped))
                    equippedByTerritory.Add(loadout.TerritoryId, equipped = new HashSet<string>());
                loadout.RemoveInvalidAssignments(this, equipped);
            }
        }
    }

    [Serializable]
    public sealed class EquipmentInstanceData
    {
        public string InstanceId;
        public string DefinitionId;
        public int Level = 1;
        public EquipmentRarity Rarity = EquipmentRarity.Common;
        public bool IsLocked;
        public int RefinementCount;
        public int FusionRank;
        public float FusionMultiplier => 1f + FusionBonus(FusionRank);
        public static float FusionBonus(int rank) => 0.15f * rank;
        public List<EquipmentAffixData> Affixes = new();

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(InstanceId) &&
            !string.IsNullOrWhiteSpace(DefinitionId);

        public void EnsureDefaults()
        {
            InstanceId = InstanceId?.Trim();
            DefinitionId = DefinitionId?.Trim();
            Level = Math.Max(1, Level);
            RefinementCount = Math.Max(0, RefinementCount);
            FusionRank = Math.Clamp(FusionRank, 0, 5);
            Affixes ??= new List<EquipmentAffixData>();

            for (int index = Affixes.Count - 1; index >= 0; index--)
            {
                EquipmentAffixData affix = Affixes[index];
                if (affix == null || !affix.IsValid)
                    Affixes.RemoveAt(index);
                else
                    affix.EnsureDefaults();
            }
        }
    }

    [Serializable]
    public sealed class EquipmentAffixData
    {
        public string AffixId;
        public EquipmentStatType StatType = EquipmentStatType.None;
        public float Value;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(AffixId) &&
            StatType != EquipmentStatType.None;

        public void EnsureDefaults()
        {
            AffixId = AffixId?.Trim();
        }
    }

    [Serializable]
    public sealed class HeroEquipmentData
    {
        public string HeroId;
        public string TerritoryId;
        public List<EquippedEquipmentSlotData> Slots = new();

        public void EnsureDefaults()
        {
            HeroId = HeroId?.Trim();
            Slots ??= new List<EquippedEquipmentSlotData>();

            HashSet<EquipmentSlot> seenSlots = new();
            for (int index = Slots.Count - 1; index >= 0; index--)
            {
                EquippedEquipmentSlotData assignment = Slots[index];
                if (assignment == null ||
                    assignment.Slot == EquipmentSlot.None ||
                    string.IsNullOrWhiteSpace(assignment.InstanceId) ||
                    !seenSlots.Add(assignment.Slot))
                {
                    Slots.RemoveAt(index);
                    continue;
                }

                assignment.InstanceId = assignment.InstanceId.Trim();
            }
        }

        public string GetEquippedInstanceId(EquipmentSlot slot)
        {
            EnsureDefaults();

            foreach (EquippedEquipmentSlotData assignment in Slots)
            {
                if (assignment != null && assignment.Slot == slot)
                    return assignment.InstanceId;
            }

            return null;
        }

        public bool ContainsInstance(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
                return false;

            EnsureDefaults();

            foreach (EquippedEquipmentSlotData assignment in Slots)
            {
                if (assignment != null && assignment.InstanceId == instanceId)
                    return true;
            }

            return false;
        }

        internal void RemoveInvalidAssignments(
            EquipmentSaveData equipmentSave,
            HashSet<string> equippedInstances
        )
        {
            for (int index = Slots.Count - 1; index >= 0; index--)
            {
                EquippedEquipmentSlotData assignment = Slots[index];
                if (assignment == null ||
                    !equipmentSave.ContainsInventoryInstance(assignment.InstanceId) ||
                    !equippedInstances.Add(assignment.InstanceId))
                {
                    Slots.RemoveAt(index);
                }
            }
        }
    }

    [Serializable]
    public sealed class EquippedEquipmentSlotData
    {
        public EquipmentSlot Slot;
        public string InstanceId;
    }
}
