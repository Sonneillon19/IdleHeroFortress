using System;
using System.Collections.Generic;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public long Gold;
        public int Gems;
        public int CurrentStage;
        public CombatProgressData CombatProgress = new();

        public int FortressRating;
        public int HighestFortressRating;
        public int FortressRatingVersion;
        public long LastOnlineUtcTicks;
        public OfflineProgressData PendingOfflineProgress;
        public long QuickExpeditionReadyAtUtcTicks;
        public long DungeonReadyAtUtcTicks;
        public bool FirstRunTutorialPending;
        public int FirstRunTutorialStep;
        public Progression.ForestChapter ForestChapter;
        public string StarterHeroId;
        public bool FirstBossEscapeHintShown;
        public bool FirstDefeatHintShown;
        public Progression.ForestGuide ForestGuide;
        public RenacerBalance Balance = new();

        public List<ResourceAmountData> Resources = new();

        public List<string> UnlockedHeroes = new();
        public List<HeroProgressData> HeroProgress = new();

        public EquipmentSaveData Equipment = new();
        public PlayerProfileData Profile = new();
        public ArmySaveData Army = new();

        public List<ProductionBuildingProgressData> ProductionBuildings = new();
        public List<ProducerProgressData> Producers = new();

        public List<MissionProgressData> MissionProgress = new();
        public string WeeklyBonusKey;

        public string ActiveTerritoryId;
        public List<TerritoryProgressData> TerritoryProgress = new();
        public List<string> ProgressFlags = new();

        public int TotalPrestigeCount
        {
            get
            {
                int total = 0;
                if (TerritoryProgress != null)
                    foreach (var territory in TerritoryProgress)
                        total += territory?.Prestige?.PrestigeCount ?? 0;
                return total;
            }
        }

        public float MasterVolume = 1f;
        public float MusicVolume = 1f;
        public float SfxVolume = 1f;

        public SaveData()
        {
            Gold = 0;
            Gems = 0;
            CurrentStage = 1;
            CombatProgress = new CombatProgressData();
            Army = new ArmySaveData();
        }

        internal void ResetAdventureLevels(IReadOnlyList<ProducerDefinition> miners)
        {
            foreach (var miner in miners)
            {
                var producer = Producers.Find(p => p?.ProducerId == miner.ProducerId);
                if (producer == null) continue;
                producer.Level = 1;
                producer.ProductionRemainder = 0;
            }

            foreach (var hero in HeroProgress)
            {
                if (hero == null) continue;
                hero.Level = 1;
                hero.Experience = 0;
            }
        }

        internal SaveData CreateSnapshot()
        {
            var copy = UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(this));
            copy.EnsureDefaults();
            return copy;
        }

        public void EnsureDefaults()
        {
            Balance ??= new RenacerBalance();
            Balance.Current ??= new BalanceCycle();
            PendingOfflineProgress?.EnsureDefaults();
            Resources ??= new List<ResourceAmountData>();
            CombatProgress ??= new CombatProgressData();
            CombatProgress.EnsureDefaults(Math.Max(1, CurrentStage));
            CurrentStage = CombatProgress.CurrentWave;

            FortressRating = Math.Max(0, FortressRating);
            HighestFortressRating = Math.Max(FortressRating, HighestFortressRating);

            UnlockedHeroes ??= new List<string>();
            HeroProgress ??= new List<HeroProgressData>();
            foreach (HeroProgressData hero in HeroProgress)
            {
                if (hero == null) continue;
                hero.Level = Math.Clamp(hero.Level, 1, Progression.UpgradeBatch.MaxCharacterLevel);
                hero.SkillRank = Math.Max(1, hero.SkillRank);
                hero.EvolutionSteps = Math.Clamp(hero.EvolutionSteps, 0, Characters.HeroDefinition.MaxEvolutionSteps);
                hero.EvolutionPieces = Math.Clamp(hero.EvolutionPieces, 0, Characters.HeroDefinition.PiecesPerEvolution - 1);
            }
            Equipment ??= new EquipmentSaveData();
            Army ??= new ArmySaveData();
            ProductionBuildings ??= new List<ProductionBuildingProgressData>();
            Producers ??= new List<ProducerProgressData>();
            foreach (ProducerProgressData producer in Producers)
                if (producer != null)
                    producer.Level = Math.Clamp(producer.Level, 1, Progression.UpgradeBatch.MaxCharacterLevel);
            MissionProgress ??= new List<MissionProgressData>();
            TerritoryProgress ??= new List<TerritoryProgressData>();
            ProgressFlags ??= new List<string>();

            EnsureLegacyResourcesMigrated();
            if (ForestChapter == Progression.ForestChapter.Legacy)
                EnsureInitialHeroesUnlocked();

            Profile ??= new PlayerProfileData();
            Profile.EnsureDefaults();
            Equipment.SetActiveTerritory(ActiveTerritoryId);
            Equipment.EnsureDefaults();
            Army.EnsureDefaults();
        }

        private void EnsureLegacyResourcesMigrated()
        {
            EnsureResourceExists(ResourceType.Gold, Gold);
            EnsureResourceExists(ResourceType.Gems, Gems);
            EnsureResourceExists(ResourceType.Stone, 0);
            EnsureResourceExists(ResourceType.Wood, 0);
            EnsureResourceExists(ResourceType.Food, 0);
            EnsureResourceExists(ResourceType.Crystal, 0);
            EnsureResourceExists(ResourceType.ForgeDust, 0);

            Gold = GetResourceAmount(ResourceType.Gold);
            Gems = (int)GetResourceAmount(ResourceType.Gems);
        }

        private void EnsureResourceExists(ResourceType resourceType, long initialAmount)
        {
            if (GetResourceData(resourceType) != null)
                return;

            Resources.Add(new ResourceAmountData
            {
                ResourceType = resourceType,
                Amount = Math.Max(0, initialAmount)
            });
        }

        public long GetResourceAmount(ResourceType resourceType)
        {
            ResourceAmountData resourceData = GetOrCreateResourceData(resourceType);
            return resourceData != null ? ClampResourceAmount(resourceType, resourceData.Amount) : 0;
        }

        private static long ResourceLimit(ResourceType type) =>
            type == ResourceType.Gold ? long.MaxValue : int.MaxValue;

        internal static long ClampResourceAmount(ResourceType type, long amount) =>
            Math.Clamp(amount, 0L, ResourceLimit(type));

        public void SetResourceAmount(ResourceType resourceType, long amount)
        {
            ResourceAmountData resourceData = GetOrCreateResourceData(resourceType);

            if (resourceData == null)
                return;

            resourceData.Amount = ClampResourceAmount(resourceType, amount);
            SyncLegacyResourceFields(resourceType, resourceData.Amount);
        }

        internal long CreditResource(ResourceType type, long amount, out long goldLost)
        {
            long previous = GetResourceAmount(type);
            long limit = ResourceLimit(type);
            long credited = Math.Clamp(amount, 0L, limit - previous);
            long updated = previous + credited;
            goldLost = type == ResourceType.Gold ? Math.Max(0L, amount - credited) : 0;
            if (goldLost > 0) Balance.LifetimeLost += Math.Min(goldLost, long.MaxValue - Balance.LifetimeLost);
            SetResourceAmount(type, updated);
            return updated;
        }

        public ResourceAmountData GetOrCreateResourceData(ResourceType resourceType)
        {
            Resources ??= new List<ResourceAmountData>();

            ResourceAmountData existing = GetResourceData(resourceType);

            if (existing != null)
                return existing;

            long initialAmount = GetLegacyInitialAmount(resourceType);

            ResourceAmountData resourceData = new ResourceAmountData
            {
                ResourceType = resourceType,
                Amount = Math.Max(0, initialAmount)
            };

            Resources.Add(resourceData);
            return resourceData;
        }

        private ResourceAmountData GetResourceData(ResourceType resourceType)
        {
            if (Resources == null)
                return null;

            foreach (ResourceAmountData resourceData in Resources)
            {
                if (resourceData != null && resourceData.ResourceType == resourceType)
                    return resourceData;
            }

            return null;
        }

        private long GetLegacyInitialAmount(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return Gold;
                case ResourceType.Gems:
                    return Gems;
                default:
                    return 0;
            }
        }

        private void SyncLegacyResourceFields(ResourceType resourceType, long amount)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    Gold = amount;
                    break;
                case ResourceType.Gems:
                    Gems = (int)amount;
                    break;
            }
        }

        private void EnsureInitialHeroesUnlocked()
        {
            AddUnlockedHeroIfMissing("knight");
            AddUnlockedHeroIfMissing("archer");
            AddUnlockedHeroIfMissing("priest");
        }

        internal void RecruitStoryHero(string heroId)
        {
            AddUnlockedHeroIfMissing(heroId);
            GetOrCreateHeroProgress(heroId);
            if (!Army.ContainsHero(heroId) && Army.SelectedHeroIds.Count < Army.MaxRosterSize)
                Army.SelectedHeroIds.Add(heroId);
            Army.RebuildCompatibilitySlots();
        }

        public void AddUnlockedHeroIfMissing(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return;

            UnlockedHeroes ??= new List<string>();

            if (!UnlockedHeroes.Contains(heroId))
                UnlockedHeroes.Add(heroId);
        }

        public HeroProgressData GetHeroProgress(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            EnsureDefaults();
            return FindHeroProgress(heroId);
        }

        internal HeroProgressData FindHeroProgress(string heroId)
        {
            if (HeroProgress == null || string.IsNullOrWhiteSpace(heroId)) return null;
            foreach (HeroProgressData progress in HeroProgress)
            {
                if (progress != null && progress.HeroId == heroId)
                    return progress;
            }

            return null;
        }

        public HeroProgressData GetOrCreateHeroProgress(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return null;

            EnsureDefaults();

            HeroProgressData progress = GetHeroProgress(heroId);

            if (progress != null)
                return progress;

            progress = new HeroProgressData
            {
                HeroId = heroId,
                Level = 1,
                MergeTier = 0,
                Experience = 0
            };

            HeroProgress.Add(progress);

            return progress;
        }



        public ProducerProgressData GetProducerProgress(string producerId)
        {
            if (string.IsNullOrWhiteSpace(producerId))
                return null;

            EnsureDefaults();

            foreach (ProducerProgressData progress in Producers)
            {
                if (progress != null && progress.ProducerId == producerId)
                    return progress;
            }

            return null;
        }

        public ProducerProgressData GetOrCreateProducerProgress(
            string producerId,
            bool startsUnlocked
        )
        {
            if (string.IsNullOrWhiteSpace(producerId))
                return null;

            EnsureDefaults();

            ProducerProgressData progress = GetProducerProgress(producerId);

            if (progress != null)
                return progress;

            progress = new ProducerProgressData
            {
                ProducerId = producerId,
                Level = 1,
                IsUnlocked = startsUnlocked,
                ProductionRemainder = 0f
            };

            Producers.Add(progress);

            return progress;
        }

        public ProductionBuildingProgressData GetProductionBuildingProgress(string buildingId)
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            EnsureDefaults();

            foreach (ProductionBuildingProgressData progress in ProductionBuildings)
            {
                if (progress != null && progress.BuildingId == buildingId)
                    return progress;
            }

            return null;
        }

        public ProductionBuildingProgressData GetOrCreateProductionBuildingProgress(
            string buildingId,
            bool startsUnlocked
        )
        {
            if (string.IsNullOrWhiteSpace(buildingId))
                return null;

            EnsureDefaults();

            ProductionBuildingProgressData progress = GetProductionBuildingProgress(buildingId);

            if (progress != null)
                return progress;

            progress = new ProductionBuildingProgressData
            {
                BuildingId = buildingId,
                Level = 1,
                IsUnlocked = startsUnlocked,
                ProductionRemainder = 0f
            };

            ProductionBuildings.Add(progress);

            return progress;
        }

        public TerritoryProgressData GetTerritoryProgress(string territoryId)
        {
            if (string.IsNullOrWhiteSpace(territoryId))
                return null;

            TerritoryProgress ??= new List<TerritoryProgressData>();

            foreach (TerritoryProgressData progress in TerritoryProgress)
            {
                if (progress != null && progress.TerritoryId == territoryId)
                    return progress;
            }

            return null;
        }

        public TerritoryProgressData GetOrCreateTerritoryProgress(
            string territoryId,
            bool startsUnlocked
        )
        {
            if (string.IsNullOrWhiteSpace(territoryId))
                return null;

            TerritoryProgress ??= new List<TerritoryProgressData>();

            TerritoryProgressData progress = GetTerritoryProgress(territoryId);

            if (progress != null)
            {
                progress.EnsureDefaults();
                return progress;
            }

            progress = new TerritoryProgressData
            {
                TerritoryId = territoryId,
                IsUnlocked = startsUnlocked,
                CurrentWave = 1,
                HighestWaveReached = 1
            };

            TerritoryProgress.Add(progress);
            return progress;
        }

        public bool IsMissionClaimed(string missionId)
        {
            if (string.IsNullOrWhiteSpace(missionId) || MissionProgress == null)
                return false;

            foreach (MissionProgressData progress in MissionProgress)
            {
                if (progress != null &&
                    progress.MissionId == missionId &&
                    progress.IsClaimed)
                {
                    return true;
                }
            }

            return false;
        }

        internal static string FirstVictoryKey(string definitionId) => "first_victory:" + definitionId;

        internal bool HasFirstVictoryEquipment(string definitionId) => HasProgressFlag(FirstVictoryKey(definitionId));

        internal bool AddFirstVictoryEquipment(EquipmentInstanceData item)
        {
            if (!AddProgressFlag(FirstVictoryKey(item.DefinitionId))) return false;
            Equipment.Inventory.Add(item);
            return true;
        }

        internal void UndoFirstVictoryEquipment(EquipmentInstanceData item)
        {
            Equipment.Inventory.Remove(item);
            ProgressFlags.Remove(FirstVictoryKey(item.DefinitionId));
        }

        public bool HasProgressFlag(string flagId)
        {
            return !string.IsNullOrWhiteSpace(flagId) &&
                   ProgressFlags != null &&
                   ProgressFlags.Contains(flagId);
        }

        public bool AddProgressFlag(string flagId)
        {
            if (string.IsNullOrWhiteSpace(flagId))
                return false;

            ProgressFlags ??= new List<string>();

            if (ProgressFlags.Contains(flagId))
                return false;

            ProgressFlags.Add(flagId);
            return true;
        }
    }

    [Serializable]
    public sealed class PlayerProfileData
    {
        public const string EquipmentOwner = "Perfil";
        public string Name = "Cadete";
        public int Appearance;
        public int Outfit;
        public int Frame;

        public void EnsureDefaults()
        {
            Name = string.IsNullOrWhiteSpace(Name) ? "Cadete" : Name.Trim();
            if (Name.Length > 16) Name = Name.Substring(0, 16);
            Appearance = Math.Clamp(Appearance, 0, 1);
            Outfit = Math.Clamp(Outfit, 0, 3);
            Frame = Math.Clamp(Frame, 0, 4);
        }

        public static int RecordWaves(SaveData save)
        {
            int waves = 0;
            foreach (var territory in save.TerritoryProgress)
                if (territory != null) waves += Math.Max(0, territory.HighestWaveReached - 1);
            return waves;
        }
    }

    [Serializable]
    public sealed class CombatProgressData
    {
        public int CurrentWave = 1;
        public int BestWaveReached = 1;

        public void EnsureDefaults(int legacyCurrentStage)
        {
            CurrentWave = Math.Max(1, CurrentWave);
            BestWaveReached = Math.Max(1, BestWaveReached);

            if (legacyCurrentStage > CurrentWave)
                CurrentWave = legacyCurrentStage;

            if (CurrentWave > BestWaveReached)
                BestWaveReached = CurrentWave;
        }

        public void SetCurrentWave(int waveNumber)
        {
            CurrentWave = Math.Max(1, waveNumber);

            if (CurrentWave > BestWaveReached)
                BestWaveReached = CurrentWave;
        }

        public void ResetCurrentWave()
        {
            CurrentWave = 1;
        }
    }

    [Serializable]
    public sealed class ResourceAmountData
    {
        public ResourceType ResourceType;
        public long Amount;
    }

    [Serializable]
    public sealed class HeroProgressData
    {
        public string HeroId;
        public int Level;
        public int SkillRank = 1;
        public int EvolutionSteps;
        public int EvolutionPieces;
        public int MergeTier;
        public int Experience;
    }


    [Serializable]
    public sealed class ProducerProgressData
    {
        public string ProducerId;
        public int Level;
        public bool IsUnlocked;
        public float ProductionRemainder;
    }

    [Serializable]
    public sealed class ProductionBuildingProgressData
    {
        public string BuildingId;
        public int Level;
        public bool IsUnlocked;
        public float ProductionRemainder;
    }

    [Serializable]
    public sealed class ArmySaveData
    {
        public const int LegacyTeamSize = 5;
        public const int DefaultMaxRosterSize = 20;

        public string ActiveFormationId = "expedition_roster";
        public int MaxRosterSize = DefaultMaxRosterSize;
        public List<string> SelectedHeroIds = new();

        // The roster lists deployed heroes. Slots also preserve gaps in the formation.
        public List<ArmySlotSaveData> ActiveSlots = new();

        public void EnsureDefaults()
        {
            MaxRosterSize = Math.Max(1, MaxRosterSize <= 0 ? DefaultMaxRosterSize : MaxRosterSize);
            ActiveFormationId = "expedition_roster";
            SelectedHeroIds ??= new List<string>();
            ActiveSlots ??= new List<ArmySlotSaveData>();

            MigrateLegacySlotsIfNeeded();
            SanitizeRoster();
            RebuildCompatibilitySlots();
        }

        public ArmySlotSaveData GetSlot(int slotIndex)
        {
            if (ActiveSlots == null)
                return null;

            foreach (ArmySlotSaveData slot in ActiveSlots)
                if (slot != null && slot.SlotIndex == slotIndex)
                    return slot;

            return null;
        }

        public bool ContainsHero(string heroId)
        {
            return !string.IsNullOrWhiteSpace(heroId) && SelectedHeroIds.Contains(heroId);
        }

        private void MigrateLegacySlotsIfNeeded()
        {
            if (SelectedHeroIds.Count > 0 || ActiveSlots == null)
                return;

            ActiveSlots.Sort((a, b) => (a?.SlotIndex ?? int.MaxValue).CompareTo(b?.SlotIndex ?? int.MaxValue));
            foreach (ArmySlotSaveData slot in ActiveSlots)
            {
                if (slot != null && slot.HasHero && !SelectedHeroIds.Contains(slot.HeroId))
                    SelectedHeroIds.Add(slot.HeroId);
            }
        }

        private void SanitizeRoster()
        {
            HashSet<string> seen = new();
            for (int i = SelectedHeroIds.Count - 1; i >= 0; i--)
            {
                string heroId = SelectedHeroIds[i];
                if (string.IsNullOrWhiteSpace(heroId) || !seen.Add(heroId))
                    SelectedHeroIds.RemoveAt(i);
            }

            if (SelectedHeroIds.Count > MaxRosterSize)
                SelectedHeroIds.RemoveRange(MaxRosterSize, SelectedHeroIds.Count - MaxRosterSize);
        }

        public void RebuildCompatibilitySlots()
        {
            if (SlotsMatchRoster()) return;
            var missing = new HashSet<string>(SelectedHeroIds);
            var slots = new ArmySlotSaveData[MaxRosterSize];
            foreach (var slot in ActiveSlots)
            {
                if (slot == null || slot.SlotIndex < 0 || slot.SlotIndex >= slots.Length ||
                    slots[slot.SlotIndex] != null) continue;
                if (!missing.Remove(slot.HeroId))
                {
                    if (!slot.Locked) continue;
                    slot.HeroId = string.Empty;
                }
                slots[slot.SlotIndex] = slot;
            }

            // Old saves only have an ordered roster. Fill free positions in that order.
            int next = 0;
            foreach (string id in SelectedHeroIds)
            {
                if (!missing.Remove(id)) continue;
                while (next < slots.Length && slots[next] != null) next++;
                if (next < slots.Length) slots[next] = new ArmySlotSaveData { HeroId = id };
            }
            ActiveSlots.Clear();
            for (int index = 0; index < slots.Length; index++)
            {
                var slot = slots[index] ?? new ArmySlotSaveData { HeroId = string.Empty };
                slot.SlotIndex = index;
                slot.Column = index % 5;
                slot.Row = index / 5;
                ActiveSlots.Add(slot);
            }
            UpdateRosterFromSlots();
        }

        internal void UpdateRosterFromSlots()
        {
            SelectedHeroIds.Clear();
            foreach (var slot in ActiveSlots)
                if (slot.HasHero) SelectedHeroIds.Add(slot.HeroId);
        }

        private bool SlotsMatchRoster()
        {
            if (ActiveSlots.Count != MaxRosterSize) return false;
            int hero = 0;
            for (int i = 0; i < ActiveSlots.Count; i++)
            {
                var slot = ActiveSlots[i];
                if (slot == null || slot.SlotIndex != i) return false;
                if (!slot.HasHero) continue;
                if (hero >= SelectedHeroIds.Count || SelectedHeroIds[hero++] != slot.HeroId) return false;
            }
            return hero == SelectedHeroIds.Count;
        }
    }

    [Serializable]
    public sealed class ArmySlotSaveData
    {
        public int SlotIndex;
        public string HeroId;
        public int Column;
        public int Row;
        public bool Locked;

        public bool HasHero => !string.IsNullOrWhiteSpace(HeroId);
    }
}
