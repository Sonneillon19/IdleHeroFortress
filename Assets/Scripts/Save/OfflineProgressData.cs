using System;
using System.Collections.Generic;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Save
{
    [Serializable]
    public sealed class OfflineProgressData
    {
        public List<ProductionReportEntry> Rewards = new();
        public float ActualSeconds;
        public float RewardedSeconds;
        public bool WasCapped;
        public int ExpeditionStartWave;
        public int ExpeditionCurrentWave;
        public int ExpeditionHighestClearedWave;
        public int WavesCleared;
        public int FarmVictories;
        public int BlockedBossWave;

        public bool HasContent => Rewards.Count > 0 || ExpeditionStartWave > 0;

        public void AddExpeditionResource(ResourceType type, long amount)
        {
            if (amount > 0)
            {
                AddReward(new ProductionReportEntry("offline_expedition", "Forgotten Forest", string.Empty,
                    type, amount, 0f, 0, 0f));
            }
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

            previous.SetGrossAmount(previous.GrossAmount + entry.GrossAmount);
            previous.SecondsWorked += entry.SecondsWorked;
        }
    }
}
