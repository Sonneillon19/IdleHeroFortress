using System;
using System.Collections.Generic;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Progression.Territories;
using UnityEngine;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class OfflineExpeditionSummary
    {
        public string TerritoryId;
        public string TerritoryName;
        public int StartWave;
        public int CurrentWave;
        public int HighestClearedWave;
        public int WavesCleared;
        public int FarmVictories;
        public int BlockedBossWave;
        public int PendingRetryWave;
        public List<string> RecruitedHeroes = new();
        public List<EquipmentInstanceData> FirstVictoryEquipment = new();

        internal string EquipmentSummary()
        {
            var database = Equipment.Services.EquipmentService.Instance?.Database;
            var names = FirstVictoryEquipment.ConvertAll(item => database?.GetById(item.DefinitionId)?.DisplayName ?? item.DefinitionId);
            return "Primera victoria: " + string.Join(" · ", names);
        }

        internal string RecruitSummary()
        {
            var database = UnityEngine.Object.FindAnyObjectByType<Characters.HeroSpawner>()?.Database;
            var names = RecruitedHeroes.ConvertAll(id => database?.GetHeroById(id)?.HeroName ?? id);
            return "Nuevos aliados: " + string.Join(" · ", names);
        }
    }

    [Serializable]
    public sealed class OfflineProgressData
    {
        public List<ProductionReportEntry> Rewards = new();
        public float ActualSeconds;
        public float RewardedSeconds;
        public bool WasCapped;
        public List<OfflineExpeditionSummary> Expeditions = new();

        // Older saves contained a single forest expedition directly on the report.
        [SerializeField] private int ExpeditionStartWave;
        [SerializeField] private int ExpeditionCurrentWave;
        [SerializeField] private int ExpeditionHighestClearedWave;
        [SerializeField] private int WavesCleared;
        [SerializeField] private int FarmVictories;
        [SerializeField] private int BlockedBossWave;

        public bool HasContent => Rewards.Count > 0 || Expeditions.Count > 0;

        internal void EnsureDefaults()
        {
            Expeditions ??= new List<OfflineExpeditionSummary>();
            foreach (var expedition in Expeditions)
                expedition.FirstVictoryEquipment ??= new List<EquipmentInstanceData>();
            Rewards ??= new List<ProductionReportEntry>();
            if (ExpeditionStartWave <= 0) return;

            var legacy = new OfflineExpeditionSummary
            {
                TerritoryId = "forgotten_forest",
                TerritoryName = Rewards.Find(r => r.ProducerId == "offline_expedition")?.ProducerName ?? "Forgotten Forest",
                StartWave = ExpeditionStartWave,
                CurrentWave = ExpeditionCurrentWave,
                HighestClearedWave = ExpeditionHighestClearedWave,
                WavesCleared = WavesCleared,
                FarmVictories = FarmVictories,
                BlockedBossWave = BlockedBossWave
            };
            Expeditions.Add(legacy);
            foreach (var entry in Rewards)
                if (entry.ProducerId == "offline_expedition")
                    entry.ProducerId = "offline_expedition:" + legacy.TerritoryId;
            ExpeditionStartWave = ExpeditionCurrentWave = ExpeditionHighestClearedWave = 0;
            WavesCleared = FarmVictories = BlockedBossWave = 0;
        }

        internal OfflineExpeditionSummary GetExpedition(TerritoryDefinition territory, int initialWave)
        {
            var existing = Expeditions.Find(e => e.TerritoryId == territory.TerritoryId);
            if (existing != null) return existing;

            var expedition = new OfflineExpeditionSummary
            {
                TerritoryId = territory.TerritoryId,
                TerritoryName = string.IsNullOrWhiteSpace(territory.DisplayName) ? territory.TerritoryId : territory.DisplayName,
                StartWave = initialWave
            };
            Expeditions.Add(expedition);
            return expedition;
        }

        internal void AddExpeditionResource(OfflineExpeditionSummary expedition, ResourceType type, long amount)
        {
            if (amount <= 0) return;
            AddReward(new ProductionReportEntry("offline_expedition:" + expedition.TerritoryId,
                expedition.TerritoryName, string.Empty, type, amount, 0f, 0, 0f));
        }

        public void AddReward(ProductionReportEntry entry)
        {
            if (entry == null || entry.AmountProduced <= 0)
                return;

            ProductionReportEntry previous = Rewards.Find(reward => reward.ProducerId == entry.ProducerId &&
                reward.ResourceType == entry.ResourceType);
            if (previous == null)
            {
                Rewards.Add(entry);
                return;
            }

            previous.SetGrossAmount(previous.GrossAmount + System.Math.Min(entry.GrossAmount, long.MaxValue - previous.GrossAmount));
            previous.SecondsWorked += entry.SecondsWorked;
        }
    }
}
