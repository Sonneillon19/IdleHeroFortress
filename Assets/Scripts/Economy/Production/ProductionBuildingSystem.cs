using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Economy.Production
{
    public sealed class ProductionBuildingSystem : MonoBehaviour
    {
        public static ProductionBuildingSystem Instance { get; private set; }

        private const float TickInterval = 1f;

        [SerializeField] private ProductionBuildingDatabase database;

        private float tickTimer;

        public ProductionBuildingDatabase Database => database;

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
            EnsureAllProductionBuildingsExist();
        }

        private void Update()
        {
            tickTimer += Time.deltaTime;

            if (tickTimer < TickInterval)
                return;

            float elapsedSeconds = tickTimer;
            tickTimer = 0f;

            ApplyProduction(elapsedSeconds, false);
        }

        public ProductionBuildingProgressData GetProgress(string buildingId)
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return null;

            ProductionBuildingDefinition definition = database != null
                ? database.GetById(buildingId)
                : null;

            bool startsUnlocked = definition != null && definition.StartsUnlocked;

            return SaveManager.Instance.CurrentSave.GetOrCreateProductionBuildingProgress(
                buildingId,
                startsUnlocked
            );
        }

        public float GetProductionPerSecond(string buildingId)
        {
            ProductionBuildingDefinition definition = database != null
                ? database.GetById(buildingId)
                : null;

            ProductionBuildingProgressData progress = GetProgress(buildingId);

            if (definition == null || progress == null || !progress.IsUnlocked)
                return 0f;

            return ProductionCalculator.GetProductionPerSecond(definition, progress.Level);
        }

        public int GetUpgradeCost(string buildingId)
        {
            ProductionBuildingDefinition definition = database != null
                ? database.GetById(buildingId)
                : null;

            ProductionBuildingProgressData progress = GetProgress(buildingId);

            if (definition == null || progress == null)
                return 0;

            return ProductionCalculator.GetUpgradeCost(definition, progress.Level);
        }

        public bool TryUpgrade(string buildingId)
        {
            ProductionBuildingDefinition definition = database != null
                ? database.GetById(buildingId)
                : null;

            ProductionBuildingProgressData progress = GetProgress(buildingId);

            if (definition == null || progress == null)
                return false;

            if (!progress.IsUnlocked)
                return false;

            if (ProductionCalculator.IsMaxLevel(definition, progress.Level))
                return false;

            int cost = ProductionCalculator.GetUpgradeCost(definition, progress.Level);

            if (!TrySpendUpgradeCost(ResourceType.Gold, cost))
                return false;

            int previousLevel = progress.Level;
            progress.Level++;

            EventBus.Publish(new BuildingLevelChangedEvent(
                buildingId,
                previousLevel,
                progress.Level
            ));

            SaveManager.Instance?.TrySave();

            Debug.Log($"[ProductionBuildingSystem] {buildingId} upgraded to level {progress.Level}");

            return true;
        }

        public void ApplyProduction(float elapsedSeconds, bool saveAfterApply)
        {
            if (elapsedSeconds <= 0f)
                return;

            if (database == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            foreach (ProductionBuildingDefinition definition in database.Buildings)
            {
                if (definition == null)
                    continue;

                ProductionBuildingProgressData progress =
                    SaveManager.Instance.CurrentSave.GetOrCreateProductionBuildingProgress(
                        definition.BuildingId,
                        definition.StartsUnlocked
                    );

                if (progress == null || !progress.IsUnlocked)
                    continue;

                float productionPerSecond =
                    ProductionCalculator.GetProductionPerSecond(definition, progress.Level);

                double totalProduced = (double)productionPerSecond * elapsedSeconds + progress.ProductionRemainder;

                long wholeAmount = totalProduced >= long.MaxValue ? long.MaxValue : (long)System.Math.Floor(totalProduced);
                progress.ProductionRemainder = wholeAmount == long.MaxValue ? 0f : (float)(totalProduced - wholeAmount);

                if (wholeAmount <= 0)
                    continue;

                ApplyResource(definition.ResourceType, wholeAmount);
            }

            if (saveAfterApply)
                SaveManager.Instance?.TrySave();
        }

        private bool TrySpendUpgradeCost(ResourceType resourceType, int amount)
        {
            if (ResourceSystem.Instance != null)
                return ResourceSystem.Instance.TrySpend(resourceType, amount);

            if (resourceType == ResourceType.Gold && GoldSystem.Instance != null)
                return GoldSystem.Instance.TrySpendGold(amount);

            Debug.LogWarning($"[ProductionBuildingSystem] Cannot spend resource. ResourceSystem missing: {resourceType}");
            return false;
        }

        private void ApplyResource(ResourceType resourceType, long amount)
        {
            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.Add(resourceType, amount);
                return;
            }

            if (resourceType == ResourceType.Gold && GoldSystem.Instance != null)
            {
                GoldSystem.Instance.AddGold(amount);
                return;
            }

            Debug.LogWarning($"[ProductionBuildingSystem] Cannot apply resource. ResourceSystem missing: {resourceType}");
        }

        private void EnsureAllProductionBuildingsExist()
        {
            if (database == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return;

            foreach (ProductionBuildingDefinition definition in database.Buildings)
            {
                if (definition == null)
                    continue;

                SaveManager.Instance.CurrentSave.GetOrCreateProductionBuildingProgress(
                    definition.BuildingId,
                    definition.StartsUnlocked
                );
            }

            SaveManager.Instance?.TrySave();
        }

        private void OnApplicationQuit()
        {
            if (SaveManager.Instance != null)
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
