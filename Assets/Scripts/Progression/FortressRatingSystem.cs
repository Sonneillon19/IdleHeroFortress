using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Fortress;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression
{
    /// <summary>
    /// Runtime owner for Fortress Rating.
    ///
    /// It listens to progression events and recalculates the account-wide rating.
    /// UI reads this system instead of recalculating independently.
    /// </summary>
    public sealed class FortressRatingSystem : MonoBehaviour
    {
        public static FortressRatingSystem Instance { get; private set; }

        [Header("Data Sources")]
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private ProducerDatabase producerDatabase;
        [SerializeField] private BuildingDatabase buildingDatabase;

        [Header("Behavior")]
        [SerializeField] private bool calculateOnStart = true;
        [SerializeField] private bool saveWhenChanged = true;
        [SerializeField] private bool logChanges;

        public int CurrentRating { get; private set; }
        public int HighestRating { get; private set; }
        public FortressRatingBreakdown LastBreakdown { get; private set; } = new FortressRatingBreakdown();

        private SaveData CurrentSave => SaveManager.Instance != null
            ? SaveManager.Instance.CurrentSave
            : null;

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

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            if (calculateOnStart)
                RecalculateAndPublish("Start");
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        public int RecalculateAndPublish(string reason = "Manual")
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return 0;

            saveData.EnsureDefaults();

            int previousRating = saveData.FortressRating;

            LastBreakdown = FortressRatingCalculator.Calculate(
                saveData,
                heroDatabase,
                producerDatabase,
                buildingDatabase
            );

            CurrentRating = Mathf.Max(0, LastBreakdown.Total);
            HighestRating = Mathf.Max(saveData.HighestFortressRating, CurrentRating);

            saveData.FortressRating = CurrentRating;
            saveData.HighestFortressRating = HighestRating;

            if (previousRating != CurrentRating)
            {
                EventBus.Publish(new FortressRatingChangedEvent(
                    previousRating,
                    CurrentRating,
                    HighestRating
                ));

                if (saveWhenChanged && SaveManager.Instance != null)
                    SaveManager.Instance.Save();

                if (logChanges)
                    Debug.Log($"[FortressRatingSystem] {previousRating} -> {CurrentRating} | Reason: {reason}");
            }

            return CurrentRating;
        }

        private void SubscribeEvents()
        {
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Subscribe<HeroStateChangedEvent>(HandleHeroReward);
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Subscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
            EventBus.Subscribe<ProducerUnlockedEvent>(HandleProducerUnlocked);
            EventBus.Subscribe<BuildingLevelChangedEvent>(HandleBuildingLevelChanged);
            EventBus.Subscribe<BuildingUnlockedEvent>(HandleBuildingUnlocked);
            EventBus.Subscribe<WaveStartedEvent>(HandleWaveStarted);
        }

        private void UnsubscribeEvents()
        {
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Unsubscribe<HeroStateChangedEvent>(HandleHeroReward);
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Unsubscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
            EventBus.Unsubscribe<ProducerUnlockedEvent>(HandleProducerUnlocked);
            EventBus.Unsubscribe<BuildingLevelChangedEvent>(HandleBuildingLevelChanged);
            EventBus.Unsubscribe<BuildingUnlockedEvent>(HandleBuildingUnlocked);
            EventBus.Unsubscribe<WaveStartedEvent>(HandleWaveStarted);
        }

        private void HandleHeroReward(HeroStateChangedEvent change)
        {
            if (change.Reason == HeroStateChangeReason.Reward)
                RecalculateAndPublish($"HeroReward:{change.HeroId}");
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent eventData)
        {
            RecalculateAndPublish($"HeroLevel:{eventData.HeroId}");
        }

        private void HandleArmyChanged(ArmyChangedEvent eventData)
        {
            RecalculateAndPublish($"Army:{eventData.Reason}");
        }

        private void HandleProducerLevelChanged(ProducerLevelChangedEvent eventData)
        {
            RecalculateAndPublish($"ProducerLevel:{eventData.ProducerId}");
        }

        private void HandleProducerUnlocked(ProducerUnlockedEvent eventData)
        {
            RecalculateAndPublish($"ProducerUnlocked:{eventData.ProducerId}");
        }

        private void HandleBuildingLevelChanged(BuildingLevelChangedEvent eventData)
        {
            RecalculateAndPublish($"BuildingLevel:{eventData.BuildingId}");
        }

        private void HandleBuildingUnlocked(BuildingUnlockedEvent eventData)
        {
            RecalculateAndPublish($"BuildingUnlocked:{eventData.BuildingId}");
        }

        private void HandleWaveStarted(WaveStartedEvent eventData)
        {
            RecalculateAndPublish($"Wave:{eventData.WaveNumber}");
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
