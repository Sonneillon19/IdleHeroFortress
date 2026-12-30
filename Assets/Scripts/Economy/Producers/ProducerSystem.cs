using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Economy.Producers
{
    public sealed class ProducerSystem : MonoBehaviour
    {
        public static ProducerSystem Instance { get; private set; }

        private const float TickInterval = 1f;

        [SerializeField] private ProducerDatabase database;
        [SerializeField] private bool applyRuntimeProduction = true;

        private float tickTimer;

        public ProducerDatabase Database => database;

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

        private void Start()
        {
            EnsureAllProducersExist();
        }

        private void Update()
        {
            if (!applyRuntimeProduction)
                return;

            tickTimer += Time.deltaTime;

            if (tickTimer < TickInterval)
                return;

            float elapsedSeconds = tickTimer;
            tickTimer = 0f;

            ApplyProduction(elapsedSeconds, false);
        }

        public ProducerProgressData GetProgress(string producerId)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return null;

            ProducerDefinition definition = database != null
                ? database.GetById(producerId)
                : null;

            bool startsUnlocked = definition != null && definition.StartsUnlocked;

            return SaveManager.Instance.CurrentSave.GetOrCreateProducerProgress(
                producerId,
                startsUnlocked
            );
        }

        public List<ProducerDefinition> GetProducersByBuildingId(string buildingId)
        {
            if (database == null)
                return new List<ProducerDefinition>();

            return database.GetByBuildingId(buildingId);
        }

        public float GetProductionPerSecond(string producerId)
        {
            ProducerDefinition definition = database != null
                ? database.GetById(producerId)
                : null;

            ProducerProgressData progress = GetProgress(producerId);

            if (definition == null || progress == null || !progress.IsUnlocked)
                return 0f;

            return ProducerCalculator.GetProductionPerSecond(definition, progress.Level);
        }

        public float GetTotalProductionPerSecondForBuilding(string buildingId)
        {
            if (database == null)
                return 0f;

            float total = 0f;

            foreach (ProducerDefinition producer in database.GetByBuildingId(buildingId))
            {
                if (producer == null)
                    continue;

                total += GetProductionPerSecond(producer.ProducerId);
            }

            return total;
        }

        public int GetUpgradeCost(string producerId)
        {
            ProducerDefinition definition = database != null
                ? database.GetById(producerId)
                : null;

            ProducerProgressData progress = GetProgress(producerId);

            if (definition == null || progress == null)
                return 0;

            return ProducerCalculator.GetUpgradeCost(definition, progress.Level);
        }

        public bool TryUpgrade(string producerId, int quantity = 1)
        {
            ProducerDefinition definition = database != null
                ? database.GetById(producerId)
                : null;

            ProducerProgressData progress = GetProgress(producerId);

            if (definition == null || progress == null)
                return false;

            if (!progress.IsUnlocked)
                return false;

            int count = ProducerCalculator.GetBatchCount(definition, progress.Level, quantity);
            if (count == 0) return false;
            long cost = ProducerCalculator.GetBatchCost(definition, progress.Level, count);
            if (!TrySpendResource(definition.UpgradeCostResource, cost))
                return false;

            RecordMineInvestment(definition, definition.UpgradeCostResource, cost);
            int previousLevel = progress.Level;
            progress.Level += count;

            EventBus.Publish(new ProducerLevelChangedEvent(
                definition.ProducerId,
                definition.BuildingId,
                previousLevel,
                progress.Level
            ));

            SaveManager.Instance?.TrySave();

            Debug.Log($"[ProducerSystem] {definition.ProducerId} upgraded to level {progress.Level}");

            return true;
        }

        public bool TryUnlock(string producerId)
        {
            ProducerDefinition definition = database != null
                ? database.GetById(producerId)
                : null;

            ProducerProgressData progress = GetProgress(producerId);

            if (definition == null || progress == null)
                return false;

            if (progress.IsUnlocked)
                return true;

            if (!TrySpendResource(definition.UnlockCostResource, definition.UnlockCost))
                return false;

            RecordMineInvestment(definition, definition.UnlockCostResource, definition.UnlockCost);
            progress.IsUnlocked = true;

            EventBus.Publish(new ProducerUnlockedEvent(
                definition.ProducerId,
                definition.BuildingId
            ));

            SaveManager.Instance?.TrySave();

            Debug.Log($"[ProducerSystem] {definition.ProducerId} unlocked.");

            return true;
        }

        private static void RecordMineInvestment(ProducerDefinition definition, ResourceType resource, long cost)
        {
            if (definition.BuildingId != "mine" || resource != ResourceType.Gold) return;
            var save = SaveManager.Instance?.CurrentSave;
            save?.GetTerritoryProgress(save.ActiveTerritoryId)?.RecordGoldInvestment(cost);
        }

        public ProductionReport ApplyProduction(float elapsedSeconds, bool saveAfterApply)
        {
            return ApplyProduction(elapsedSeconds, saveAfterApply, false);
        }

        public ProductionReport ApplyProduction(
            float elapsedSeconds,
            bool saveAfterApply,
            bool isOfflineProduction
        )
        {
            return ApplyProduction(elapsedSeconds, saveAfterApply, isOfflineProduction, true, true);
        }

        public ProductionReport PreviewProduction(
            float elapsedSeconds,
            bool isOfflineProduction
        )
        {
            return ApplyProduction(elapsedSeconds, false, isOfflineProduction, false, false);
        }

        private ProductionReport ApplyProduction(
            float elapsedSeconds,
            bool saveAfterApply,
            bool isOfflineProduction,
            bool applyResources,
            bool updateRemainders
        )
        {
            ProductionReport report = new ProductionReport(Mathf.Max(0f, elapsedSeconds));

            if (elapsedSeconds <= 0f)
                return report;

            if (database == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return report;

            foreach (ProducerDefinition definition in database.Producers)
            {
                if (definition == null)
                    continue;

                ProducerProgressData progress =
                    SaveManager.Instance.CurrentSave.GetOrCreateProducerProgress(
                        definition.ProducerId,
                        definition.StartsUnlocked
                    );

                ProductionReport producerReport = ProductionReportBuilder.BuildProducerReport(
                    definition,
                    progress,
                    elapsedSeconds,
                    updateRemainders
                );

                foreach (ProductionReportEntry entry in producerReport.Entries)
                    report.AddEntry(entry);
            }

            if (applyResources)
                ApplyReportResources(report);

            if (report.HasProduction)
            {
                EventBus.Publish(new ProductionReportGeneratedEvent(
                    report,
                    isOfflineProduction
                ));
            }

            if (saveAfterApply)
                SaveManager.Instance?.TrySave();

            return report;
        }

        private bool TrySpendResource(ResourceType resourceType, long amount)
        {
            if (ResourceSystem.Instance == null)
            {
                Debug.LogWarning($"[ProducerSystem] Cannot spend resource. ResourceSystem missing: {resourceType}");
                return false;
            }

            return ResourceSystem.Instance.TrySpend(resourceType, amount);
        }

        public void ApplyReportResources(ProductionReport report)
        {
            ApplyReportResources(report, 1);
        }

        public void ApplyReportResources(ProductionReport report, int multiplier)
        {
            if (report == null || !report.HasProduction)
                return;

            int safeMultiplier = Mathf.Max(1, multiplier);

            if (ResourceSystem.Instance == null)
            {
                Debug.LogWarning("[ProducerSystem] Cannot apply production report. ResourceSystem missing.");
                return;
            }

            foreach (ResourceType resourceType in System.Enum.GetValues(typeof(ResourceType)))
            {
                long amount = report.GetTotalForResource(resourceType);

                if (amount > 0)
                    ResourceSystem.Instance.Add(resourceType, amount > long.MaxValue / safeMultiplier ? long.MaxValue : amount * safeMultiplier);
            }
        }

        private void EnsureAllProducersExist()
        {
            if (database == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            foreach (ProducerDefinition definition in database.Producers)
            {
                if (definition == null)
                    continue;

                SaveManager.Instance.CurrentSave.GetOrCreateProducerProgress(
                    definition.ProducerId,
                    definition.StartsUnlocked
                );
            }

            SaveManager.Instance?.TrySave();
        }

        private void OnApplicationQuit()
        {
            if (applyRuntimeProduction && SaveManager.Instance != null)
                ApplyProduction(tickTimer, false);

            SaveManager.Instance?.TrySave(logSuccess: false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
