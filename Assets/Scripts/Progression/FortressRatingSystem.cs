using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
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

        [Header("Behavior")]
        [SerializeField] private bool calculateOnStart = true;
        [SerializeField] private bool saveWhenChanged = true;
        [SerializeField] private bool logChanges;

        public int CurrentRating { get; private set; }
        private int profileLevel;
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

            LastBreakdown = FortressRatingCalculator.Calculate(saveData);
            profileLevel = FortressRatingCalculator.ProfileLevel(saveData);

            CurrentRating = Mathf.Max(0, LastBreakdown.Total);
            bool migrated = saveData.FortressRatingVersion != FortressRatingCalculator.Version;
            HighestRating = migrated ? CurrentRating : Mathf.Max(saveData.HighestFortressRating, CurrentRating);
            saveData.FortressRatingVersion = FortressRatingCalculator.Version;

            saveData.FortressRating = CurrentRating;
            saveData.HighestFortressRating = HighestRating;

            if (migrated || previousRating != CurrentRating)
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
            EventBus.Subscribe<TerritoryProgressChangedEvent>(HandleTerritoryProgress);
            EventBus.Subscribe<HeroEquipmentChangedEvent>(HandleEquipment);
            EventBus.Subscribe<ForgeOperationCompletedEvent>(HandleForge);
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        private void UnsubscribeEvents()
        {
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(HandleTerritoryProgress);
            EventBus.Unsubscribe<HeroEquipmentChangedEvent>(HandleEquipment);
            EventBus.Unsubscribe<ForgeOperationCompletedEvent>(HandleForge);
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        private void HandleTerritoryProgress(TerritoryProgressChangedEvent change)
        {
            if (CurrentSave != null && FortressRatingCalculator.ProfileLevel(CurrentSave) != profileLevel)
                RecalculateAndPublish("Profile level");
        }

        private void HandleEquipment(HeroEquipmentChangedEvent change)
        {
            if (change.HeroId == PlayerProfileData.EquipmentOwner)
                RecalculateAndPublish("Profile equipment");
        }

        private void HandleForge(ForgeOperationCompletedEvent change)
        {
            if (change.Result.Success && CurrentSave?.Equipment.GetHeroLoadout(PlayerProfileData.EquipmentOwner)
                ?.ContainsInstance(change.Result.InstanceId) == true)
                RecalculateAndPublish("Equipped item changed");
        }

        private void HandleArmyChanged(ArmyChangedEvent change)
        {
            if (change.Reason == "SaveRebuilt")
                RecalculateAndPublish(change.Reason);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
