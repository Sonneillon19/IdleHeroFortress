using System;
using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    public sealed class TerritoryManager : MonoBehaviour
    {
        public static TerritoryManager Instance { get; private set; }

        [Header("Data")]
        [SerializeField] private TerritoryDatabase territoryDatabase;

        [Header("Persistence")]
        [SerializeField] private bool saveOnTerritoryChange = true;
        [SerializeField] private bool saveOnUnlock = true;

        [Header("Debug")]
        [SerializeField] private bool logStateChanges;

        public TerritoryDatabase Database => territoryDatabase;
        public TerritoryDefinition ActiveTerritory { get; private set; }
        public TerritoryProgressData ActiveProgress { get; private set; }
        public bool IsReady { get; private set; }

        private Coroutine initializationCoroutine;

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
            initializationCoroutine = StartCoroutine(InitializeWhenSaveIsReady());
        }

        private IEnumerator InitializeWhenSaveIsReady()
        {
            while (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                yield return null;

            InitializeFromSave();
            initializationCoroutine = null;
        }

        /// <summary>
        /// Rebinds the runtime territory context to SaveManager.CurrentSave.
        /// Use this after loading, deleting or replacing the active save.
        /// </summary>
        public bool ReloadFromCurrentSave()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                return false;

            IsReady = false;
            ActiveTerritory = null;
            ActiveProgress = null;
            InitializeFromSave();
            return IsReady;
        }

        public TerritoryDefinition GetTerritory(string territoryId)
        {
            return territoryDatabase != null ? territoryDatabase.GetById(territoryId) : null;
        }

        public TerritoryProgressData GetProgress(string territoryId)
        {
            SaveData saveData = SaveManager.Instance?.CurrentSave;
            return saveData?.GetTerritoryProgress(territoryId);
        }

        public bool IsUnlocked(string territoryId)
        {
            TerritoryProgressData progress = GetProgress(territoryId);
            return progress != null && progress.IsUnlocked;
        }

        public bool TrySetActiveTerritory(string territoryId)
        {
            if (!IsReady || string.IsNullOrWhiteSpace(territoryId))
                return false;

            TerritoryDefinition territory = GetTerritory(territoryId);
            TerritoryProgressData progress = GetProgress(territoryId);

            if (territory == null || progress == null || !progress.IsUnlocked)
                return false;

            if (territory == ActiveTerritory) return true;

            string previousTerritoryId = ActiveTerritory != null
                ? ActiveTerritory.TerritoryId
                : string.Empty;

            SaveManager saveManager = SaveManager.Instance;
            SaveData saveData = saveManager != null ? saveManager.CurrentSave : null;

            var miners = ProducerSystem.Instance?.GetProducersByBuildingId("mine");
            if (saveData == null || miners == null)
                return false;

            // Commit the complete trip before changing the running expedition.
            if (saveOnTerritoryChange)
            {
                var candidate = saveData.CreateSnapshot();
                StartAdventure(candidate, candidate.GetTerritoryProgress(territory.TerritoryId), miners);
                if (!saveManager.TrySaveSnapshot(candidate)) return false;
            }

            long previousGold = saveData.Gold;
            StartAdventure(saveData, progress, miners);
            ActiveTerritory = territory;
            ActiveProgress = progress;

            EventBus.Publish(new TerritoryChangedEvent(
                previousTerritoryId,
                territory.TerritoryId
            ));
            ResourceSystem.Instance?.PublishResourceChanged(ResourceType.Gold, previousGold, 0);

            if (logStateChanges)
            {
                Debug.Log(
                    $"[TerritoryManager] Active territory: {territory.DisplayName} " +
                    $"({territory.TerritoryId}), wave {progress.CurrentWave}."
                );
            }

            return true;
        }

        private static void StartAdventure(SaveData save, TerritoryProgressData destination,
            System.Collections.Generic.IReadOnlyList<ProducerDefinition> miners)
        {
            destination.ResetExpedition();
            save.ActiveTerritoryId = destination.TerritoryId;
            save.Equipment.SetActiveTerritory(destination.TerritoryId);
            save.ResetAdventureLevels(miners);
            save.SetResourceAmount(ResourceType.Gold, 0);
            save.CombatProgress.ResetCurrentWave();
            save.CurrentStage = 1;
            save.Balance.Current = new BalanceCycle();
        }

        public void SetActiveWaveProgress(
            int currentWave,
            int highestWaveReached,
            bool saveToDisk
        )
        {
            if (!TryGetSaveContext(out SaveManager saveManager, out SaveData saveData))
                return;

            ActiveProgress.SetWaveProgress(currentWave, highestWaveReached);
            MirrorActiveProgressToLegacySave(saveData);

            EventBus.Publish(new TerritoryProgressChangedEvent(
                ActiveTerritory.TerritoryId,
                ActiveProgress.CurrentWave,
                ActiveProgress.HighestWaveReached
            ));

            EvaluateUnlocks(saveToDisk: false);

            if (saveToDisk)
                saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);
        }

        public void PersistActiveProgress(bool saveToDisk)
        {
            if (!TryGetSaveContext(out SaveManager saveManager, out SaveData saveData))
                return;

            ActiveProgress.EnsureDefaults();
            MirrorActiveProgressToLegacySave(saveData);

            EventBus.Publish(new TerritoryProgressChangedEvent(
                ActiveTerritory.TerritoryId,
                ActiveProgress.CurrentWave,
                ActiveProgress.HighestWaveReached
            ));

            EvaluateUnlocks(saveToDisk: false);

            if (saveToDisk)
                saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);
        }

        private bool TryGetSaveContext(out SaveManager saveManager, out SaveData saveData)
        {
            saveManager = null;
            saveData = null;

            if (!IsReady || ActiveProgress == null || ActiveTerritory == null)
                return false;

            saveManager = SaveManager.Instance;
            saveData = saveManager != null ? saveManager.CurrentSave : null;

            if (saveData == null)
                return false;

            saveData.EnsureDefaults();
            saveData.CombatProgress ??= new CombatProgressData();
            return true;
        }

        private void MirrorActiveProgressToLegacySave(SaveData saveData)
        {
            saveData.CombatProgress.SetCurrentWave(ActiveProgress.CurrentWave);
            saveData.CombatProgress.BestWaveReached = Math.Max(
                saveData.CombatProgress.BestWaveReached,
                ActiveProgress.HighestWaveReached
            );
            saveData.CurrentStage = ActiveProgress.CurrentWave;
        }

        public bool TryUnlockTerritory(string territoryId, bool saveToDisk = true)
        {
            TerritoryDefinition territory = GetTerritory(territoryId);
            TerritoryProgressData progress = GetProgress(territoryId);

            if (territory == null || progress == null)
                return false;

            if (progress.IsUnlocked)
                return true;

            if (!AreUnlockConditionsMet(territory))
                return false;

            progress.IsUnlocked = true;
            EventBus.Publish(new TerritoryUnlockedEvent(territoryId));

            if (saveToDisk && saveOnUnlock)
                SaveManager.Instance?.TrySave();

            return true;
        }

        public void EvaluateUnlocks(bool saveToDisk = true)
        {
            if (!IsReady || territoryDatabase == null)
                return;

            bool changed = false;

            for (int i = 0; i < territoryDatabase.Territories.Count; i++)
            {
                TerritoryDefinition territory = territoryDatabase.Territories[i];

                if (territory == null)
                    continue;

                TerritoryProgressData progress = GetProgress(territory.TerritoryId);

                if (progress == null || progress.IsUnlocked)
                    continue;

                if (!AreUnlockConditionsMet(territory))
                    continue;

                progress.IsUnlocked = true;
                changed = true;
                EventBus.Publish(new TerritoryUnlockedEvent(territory.TerritoryId));
            }

            if (changed && saveToDisk && saveOnUnlock)
                SaveManager.Instance?.TrySave();
        }

        public bool AreUnlockConditionsMet(TerritoryDefinition territory)
        {
            if (territory == null)
                return false;

            var previous = territoryDatabase?.Previous(territory);
            if (previous != null)
            {
                var progress = GetProgress(previous.TerritoryId);
                // The next wave is reached only after the boss has been defeated.
                if (progress == null || !progress.IsUnlocked ||
                    progress.HighestWaveReached <= TerritoryDatabase.RequiredClearedWave)
                    return false;
            }
            else if (territory.StartsUnlocked || territory == territoryDatabase?.GetDefault())
                return true;

            if (territory.UnlockConditions == null || territory.UnlockConditions.Count == 0)
                return previous != null;

            bool requiresAll = territory.UnlockCombination == TerritoryUnlockCombinationMode.All;

            for (int i = 0; i < territory.UnlockConditions.Count; i++)
            {
                TerritoryUnlockCondition condition = territory.UnlockConditions[i];
                bool met = IsConditionMet(condition);

                if (requiresAll && !met)
                    return false;

                if (!requiresAll && met)
                    return true;
            }

            return requiresAll;
        }

        private bool IsConditionMet(TerritoryUnlockCondition condition)
        {
            if (condition == null)
                return false;

            SaveData saveData = SaveManager.Instance?.CurrentSave;

            if (saveData == null)
                return false;

            switch (condition.ConditionType)
            {
                case TerritoryUnlockConditionType.None:
                    return true;

                case TerritoryUnlockConditionType.ReachWaveInTerritory:
                {
                    TerritoryProgressData progress = saveData.GetTerritoryProgress(condition.TargetId);
                    return progress != null &&
                           progress.HighestWaveReached >= Mathf.Max(1, condition.RequiredAmount);
                }

                case TerritoryUnlockConditionType.HeroUnlocked:
                    return saveData.UnlockedHeroes != null &&
                           saveData.UnlockedHeroes.Contains(condition.TargetId);

                case TerritoryUnlockConditionType.FortressRating:
                    return saveData.HighestFortressRating >= Mathf.Max(0, condition.RequiredAmount);

                case TerritoryUnlockConditionType.MissionClaimed:
                    return saveData.IsMissionClaimed(condition.TargetId);

                case TerritoryUnlockConditionType.ResourceAmount:
                    return saveData.GetResourceAmount(condition.ResourceType) >=
                           Mathf.Max(0, condition.RequiredAmount);

                case TerritoryUnlockConditionType.ProgressFlag:
                    return saveData.HasProgressFlag(condition.TargetId);

                default:
                    return false;
            }
        }

        private void InitializeFromSave()
        {
            if (territoryDatabase == null)
            {
                Debug.LogError("[TerritoryManager] TerritoryDatabase is not assigned.", this);
                return;
            }

            TerritoryDefinition defaultTerritory = territoryDatabase.GetDefault();

            if (defaultTerritory == null || string.IsNullOrWhiteSpace(defaultTerritory.TerritoryId))
            {
                Debug.LogError("[TerritoryManager] No valid default territory exists.", this);
                return;
            }

            SaveData saveData = SaveManager.Instance.CurrentSave;
            saveData.EnsureDefaults();

            bool hadTerritoryProgress = saveData.TerritoryProgress.Count > 0;

            for (int i = 0; i < territoryDatabase.Territories.Count; i++)
            {
                TerritoryDefinition territory = territoryDatabase.Territories[i];

                if (territory == null || string.IsNullOrWhiteSpace(territory.TerritoryId))
                    continue;

                TerritoryProgressData progress = saveData.GetOrCreateTerritoryProgress(
                    territory.TerritoryId,
                    territory == defaultTerritory
                );

                if (!hadTerritoryProgress && territory == defaultTerritory)
                {
                    progress.IsUnlocked = true;
                    progress.SetWaveProgress(
                        saveData.CombatProgress.CurrentWave,
                        saveData.CombatProgress.BestWaveReached
                    );
                }
            }

            TerritoryProgressData defaultProgress = saveData.GetOrCreateTerritoryProgress(
                defaultTerritory.TerritoryId,
                true
            );
            defaultProgress.IsUnlocked = true;

            TerritoryDefinition requestedTerritory = territoryDatabase.GetById(
                saveData.ActiveTerritoryId
            );

            TerritoryProgressData requestedProgress = requestedTerritory != null
                ? saveData.GetTerritoryProgress(requestedTerritory.TerritoryId)
                : null;

            if (requestedTerritory == null || requestedProgress == null || !requestedProgress.IsUnlocked)
            {
                requestedTerritory = defaultTerritory;
                requestedProgress = defaultProgress;
                saveData.ActiveTerritoryId = defaultTerritory.TerritoryId;
            }

            saveData.Equipment.SetActiveTerritory(requestedTerritory.TerritoryId);
            ActiveTerritory = requestedTerritory;
            ActiveProgress = requestedProgress;
            IsReady = true;

            EvaluateUnlocks(saveToDisk: false);
            SaveManager.Instance?.TrySave();

            EventBus.Publish(new TerritoryChangedEvent(
                string.Empty,
                ActiveTerritory.TerritoryId
            ));

            EventBus.Publish(new TerritoryProgressChangedEvent(
                ActiveTerritory.TerritoryId,
                ActiveProgress.CurrentWave,
                ActiveProgress.HighestWaveReached
            ));

            if (logStateChanges)
            {
                Debug.Log(
                    $"[TerritoryManager] Ready. Active territory: " +
                    $"{ActiveTerritory.TerritoryId}, wave {ActiveProgress.CurrentWave}."
                );
            }
        }

        private void OnDestroy()
        {
            if (initializationCoroutine != null)
                StopCoroutine(initializationCoroutine);

            if (Instance == this)
                Instance = null;
        }
    }
}
