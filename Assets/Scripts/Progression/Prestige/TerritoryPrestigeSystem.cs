using System;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Progression.Meta;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression.Prestige
{
    public sealed class TerritoryPrestigeSystem : MonoBehaviour
    {
        public static TerritoryPrestigeSystem Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private TerritoryPrestigeSettings settings;

        [Header("Runtime References")]
        [Tooltip("Optional. Auto-resolved at runtime when left empty.")]
        [SerializeField] private WaveManager waveManager;

        public TerritoryPrestigeSettings Settings => settings;
        public bool IsProcessing { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
                transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        public TerritoryPrestigePreview GetActivePreview()
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryDefinition territory = territoryManager?.ActiveTerritory;
            TerritoryProgressData progress = territoryManager?.ActiveProgress;

            if (territory == null || progress == null || settings == null)
                return default;

            progress.EnsureDefaults();
            long reward = ApplyRewardMultiplier(territory, TerritoryPrestigeRewardCalculator.Calculate(
                progress.HighestWaveThisPrestigeCycle,
                settings));

            return new TerritoryPrestigePreview(
                territory.TerritoryId,
                territory.DisplayName,
                progress.CurrentWave,
                progress.HighestWaveThisPrestigeCycle,
                progress.HighestWaveReached,
                progress.Prestige.PrestigeCount,
                progress.Prestige.UnspentCurrency,
                reward,
                TerritoryPrestigeRewardCalculator.FindNextWaveForHigherReward(
                    progress.HighestWaveThisPrestigeCycle,
                    settings),
                reward > 0L && progress.HighestWaveThisPrestigeCycle >= settings.SafeMinimumCycleWave,
                territory.LegacyTree != null ? territory.LegacyTree.CurrencyDisplayName :
                string.IsNullOrWhiteSpace(settings.DefaultCurrencyName)
                    ? "Legacy Essence"
                    : settings.DefaultCurrencyName);
        }

        public long GetCurrency(string territoryId)
        {
            TerritoryProgressData progress = TerritoryManager.Instance?.GetProgress(territoryId);
            progress?.EnsureDefaults();
            return progress?.Prestige?.UnspentCurrency ?? 0L;
        }

        public bool TrySpendCurrency(string territoryId, long amount)
        {
            if (amount <= 0L)
                return false;

            TerritoryProgressData progress = TerritoryManager.Instance?.GetProgress(territoryId);
            if (progress?.Prestige == null || progress.Prestige.UnspentCurrency < amount)
                return false;

            long previous = progress.Prestige.UnspentCurrency;
            progress.Prestige.UnspentCurrency -= amount;
            SaveManager.Instance?.TrySave();
            EventBus.Publish(new TerritoryPrestigeCurrencyChangedEvent(
                territoryId,
                previous,
                progress.Prestige.UnspentCurrency));
            return true;
        }

        /// <summary>Development-only helper used by the central Developer Console.</summary>
        public bool AddActiveCurrencyForDebug(long amount)
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            return false;
#else
            if (amount <= 0L)
                return false;

            TerritoryProgressData progress = TerritoryManager.Instance?.ActiveProgress;
            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            if (progress?.Prestige == null || territory == null)
                return false;

            long previous = progress.Prestige.UnspentCurrency;
            progress.Prestige.UnspentCurrency += amount;
            progress.Prestige.LifetimeCurrencyEarned = Math.Max(
                progress.Prestige.LifetimeCurrencyEarned,
                progress.Prestige.UnspentCurrency);
            SaveManager.Instance?.TrySave(logSuccess: false);
            EventBus.Publish(new TerritoryPrestigeCurrencyChangedEvent(
                territory.TerritoryId,
                previous,
                progress.Prestige.UnspentCurrency));
            return true;
#endif
        }

        /// <summary>Development-only helper used by the central Developer Console.</summary>
        public bool SetActiveCurrencyForDebug(long amount)
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            return false;
#else
            TerritoryProgressData progress = TerritoryManager.Instance?.ActiveProgress;
            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            if (progress?.Prestige == null || territory == null)
                return false;

            long safeAmount = Math.Max(0L, amount);
            long previous = progress.Prestige.UnspentCurrency;
            progress.Prestige.UnspentCurrency = safeAmount;
            progress.Prestige.LifetimeCurrencyEarned = Math.Max(
                progress.Prestige.LifetimeCurrencyEarned,
                safeAmount);
            SaveManager.Instance?.TrySave(logSuccess: false);
            EventBus.Publish(new TerritoryPrestigeCurrencyChangedEvent(
                territory.TerritoryId,
                previous,
                safeAmount));
            return true;
#endif
        }

        public TerritoryPrestigeResult PrestigeActiveTerritory()
        {
            if (IsProcessing)
                return Fail(TerritoryPrestigeFailureReason.AlreadyProcessing, "A Prestige reset is already being processed.");

            if (settings == null)
                return Fail(TerritoryPrestigeFailureReason.ServiceUnavailable, "TerritoryPrestigeSettings is not assigned.");

            TerritoryManager territoryManager = TerritoryManager.Instance;
            TerritoryDefinition territory = territoryManager?.ActiveTerritory;
            TerritoryProgressData progress = territoryManager?.ActiveProgress;
            SaveManager saveManager = SaveManager.Instance;
            SaveData saveData = saveManager?.CurrentSave;

            if (territory == null || progress == null)
                return Fail(TerritoryPrestigeFailureReason.TerritoryUnavailable, "No active territory is available.");

            if (saveData == null)
                return Fail(TerritoryPrestigeFailureReason.SaveUnavailable, "Save data is unavailable.");

            progress.EnsureDefaults();
            int cycleBestWave = progress.HighestWaveThisPrestigeCycle;
            long reward = ApplyRewardMultiplier(territory, TerritoryPrestigeRewardCalculator.Calculate(cycleBestWave, settings));

            if (cycleBestWave < settings.SafeMinimumCycleWave || reward <= 0L)
                return Fail(TerritoryPrestigeFailureReason.NotEligible,
                    $"Reach wave {settings.SafeMinimumCycleWave} in the current cycle before using Prestige.", territory.TerritoryId);

            IsProcessing = true;
            try
            {
                EventBus.Publish(new TerritoryPrestigeStartedEvent(
                    territory.TerritoryId,
                    cycleBestWave,
                    reward));

                EncounterDirector.Instance?.CancelCurrentEncounter("Territory Prestige started.");

                long previousCurrency = progress.Prestige.UnspentCurrency;
                saveData.Balance.FinishCycle(saveData.TotalPrestigeCount, cycleBestWave);
                progress.Prestige.RegisterPrestige(cycleBestWave, reward, DateTime.UtcNow.Ticks);
                progress.ResetExpeditionForPrestige();
                ResetLevels(saveData);

                ResetConfiguredResources();
                territoryManager.PersistActiveProgress(saveToDisk: false);

                ResolveWaveManager()?.ResetActiveTerritoryAfterPrestige();

                if (settings.SaveImmediately)
                    saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);

                EventBus.Publish(new TerritoryPrestigeCurrencyChangedEvent(
                    territory.TerritoryId,
                    previousCurrency,
                    progress.Prestige.UnspentCurrency));

                TerritoryPrestigeResult result = TerritoryPrestigeResult.Completed(
                    territory.TerritoryId,
                    cycleBestWave,
                    reward,
                    progress.Prestige.UnspentCurrency,
                    $"Renacer completado. Recibiste {reward:N0} {territory.LegacyTree?.CurrencyDisplayName ?? settings.DefaultCurrencyName}.");

                EventBus.Publish(new TerritoryPrestigeCompletedEvent(result));

                if (settings.LogOperations)
                    Debug.Log($"[TerritoryPrestigeSystem] {result.Message} Territory={territory.TerritoryId}, CycleWave={cycleBestWave}.", this);

                return result;
            }
            finally
            {
                IsProcessing = false;
            }
        }


        private static void ResetLevels(SaveData save)
        {
            var miners = ProducerSystem.Instance?.GetProducersByBuildingId("mine");
            if (miners != null)
            {
                foreach (ProducerDefinition miner in miners)
                {
                    if (miner == null) continue;
                    ProducerProgressData producer = save.GetProducerProgress(miner.ProducerId);
                    if (producer == null) continue;
                    producer.Level = 1;
                    producer.ProductionRemainder = 0;
                }
            }

            foreach (HeroProgressData hero in save.HeroProgress.ToArray())
            {
                if (hero == null) continue;
                int previous = hero.Level;
                hero.Level = 1;
                hero.Experience = 0;
                EventBus.Publish(new HeroLevelChangedEvent(hero.HeroId, previous, 1, HeroProgressChangeReason.Prestige));
            }
        }

        private static long ApplyRewardMultiplier(TerritoryDefinition territory, long baseReward)
        {
            float multiplier = TerritoryRuntimeModifierResolver.Resolve(
                territory,
                MetaModifierType.PrestigeRewardMultiplier,
                1f);
            return Math.Max(0L, (long)Math.Floor(baseReward * multiplier));
        }

        private void ResetConfiguredResources()
        {
            if (settings.ResourcesResetToZero == null || ResourceSystem.Instance == null)
                return;

            for (int index = 0; index < settings.ResourcesResetToZero.Count; index++)
            {
                ResourceType resourceType = settings.ResourcesResetToZero[index];

                // Premium currency is deliberately protected from every territory reset.
                if (resourceType == ResourceType.Gems)
                {
                    Debug.LogWarning("[TerritoryPrestigeSystem] Gems were ignored by the reset policy.", this);
                    continue;
                }

                ResourceSystem.Instance.SetAmount(resourceType, 0);
            }
        }

        private WaveManager ResolveWaveManager()
        {
            if (waveManager == null)
                waveManager = FindFirstObjectByType<WaveManager>();
            return waveManager;
        }

        private static TerritoryPrestigeResult Fail(
            TerritoryPrestigeFailureReason reason,
            string message,
            string territoryId = "")
        {
            TerritoryPrestigeResult result = TerritoryPrestigeResult.Failed(reason, territoryId, message);
            EventBus.Publish(new TerritoryPrestigeCompletedEvent(result));
            return result;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
