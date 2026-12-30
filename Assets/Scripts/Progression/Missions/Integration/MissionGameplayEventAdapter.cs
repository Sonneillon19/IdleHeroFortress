using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment.Services;
using UnityEngine;

public sealed class MissionGameplayEventAdapter : MonoBehaviour
{
    private static MissionGameplayEventAdapter instance;
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        if (transform.parent != null)
            transform.SetParent(null);

        DontDestroyOnLoad(gameObject);
    }
    private void OnEnable()
    {
        EventBus.Subscribe<EnemyDiedEvent>(HandleEnemyDied);
        EventBus.Subscribe<WaveStartedEvent>(HandleWaveStarted);
        EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
        EventBus.Subscribe<BuildingLevelChangedEvent>(HandleBuildingLevelChanged);
        EventBus.Subscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
        EventBus.Subscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
        EventBus.Subscribe<ResourceChangedEvent>(HandleResourceChanged);
        EventBus.Subscribe<FortressRatingChangedEvent>(HandleFortressRatingChanged);
        EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
        EventBus.Subscribe<OfflineRewardClaimedEvent>(HandleOfflineRewardClaimed);
        EventBus.Subscribe<InventoryChangedEvent>(HandleInventoryChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EnemyDiedEvent>(HandleEnemyDied);
        EventBus.Unsubscribe<WaveStartedEvent>(HandleWaveStarted);
        EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
        EventBus.Unsubscribe<BuildingLevelChangedEvent>(HandleBuildingLevelChanged);
        EventBus.Unsubscribe<ProducerLevelChangedEvent>(HandleProducerLevelChanged);
        EventBus.Unsubscribe<TerritoryChangedEvent>(HandleTerritoryChanged);
        EventBus.Unsubscribe<ResourceChangedEvent>(HandleResourceChanged);
        EventBus.Unsubscribe<FortressRatingChangedEvent>(HandleFortressRatingChanged);
        EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
        EventBus.Unsubscribe<OfflineRewardClaimedEvent>(HandleOfflineRewardClaimed);
        EventBus.Unsubscribe<InventoryChangedEvent>(HandleInventoryChanged);
    }
    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
    private static void HandleEnemyDied(EnemyDiedEvent evt)
    {
        string targetId = evt.EnemyObject != null
            ? evt.EnemyObject.name.Replace("(Clone)", string.Empty).Trim()
            : string.Empty;

        Report(MissionObjectiveType.KillEnemies, targetId, 1, false);
    }

    private static void HandleWaveStarted(WaveStartedEvent evt)
    {
        string territoryId = IdleHeroFortress.Progression.Territories.TerritoryManager.Instance?.ActiveTerritory?.TerritoryId;
        Report(MissionObjectiveType.ReachWave, territoryId ?? string.Empty, evt.WaveNumber, true);
    }

    private static void HandleHeroLevelChanged(HeroLevelChangedEvent evt)
    {
        int gainedLevels = Mathf.Max(0, evt.NewLevel - evt.PreviousLevel);
        Report(MissionObjectiveType.UpgradeHero, evt.HeroId, gainedLevels, false);
        if (evt.NewLevel >= IdleHeroFortress.Progression.UpgradeBatch.MaxCharacterLevel)
            MissionSystem.Instance?.CheckLevelMilestone();
    }

    private static void HandleBuildingLevelChanged(BuildingLevelChangedEvent evt)
    {
        int gainedLevels = Mathf.Max(0, evt.NewLevel - evt.PreviousLevel);
        Report(MissionObjectiveType.UpgradeBuilding, evt.BuildingId, gainedLevels, false);
    }

    private static void HandleProducerLevelChanged(ProducerLevelChangedEvent evt)
    {
        Report(MissionObjectiveType.UpgradeBuilding, evt.BuildingId, evt.NewLevel - evt.PreviousLevel, false);
        if (evt.NewLevel >= IdleHeroFortress.Progression.UpgradeBatch.MaxCharacterLevel)
            MissionSystem.Instance?.CheckLevelMilestone();
    }

    private static void HandleTerritoryChanged(TerritoryChangedEvent evt) =>
        MissionSystem.Instance?.CheckLevelMilestone();

    private static void HandleResourceChanged(ResourceChangedEvent evt)
    {
        if (evt.Difference > 0)
        {
            Report(MissionObjectiveType.EarnResource, evt.ResourceType.ToString(), evt.Difference, false);
            return;
        }

        if (evt.Difference < 0)
            Report(MissionObjectiveType.SpendResource, evt.ResourceType.ToString(), Mathf.Abs(evt.Difference), false);
    }

    private static void HandleFortressRatingChanged(FortressRatingChangedEvent evt)
    {
        Report(MissionObjectiveType.IncreaseFortressRating, string.Empty, evt.NewRating, true);
    }

    private static void HandleArmyChanged(ArmyChangedEvent evt)
    {
        if (!string.Equals(evt.Reason, "AssignHeroToSlot", System.StringComparison.Ordinal))
            return;

        Report(MissionObjectiveType.AssignHeroToArmy, string.Empty, 1, false);
    }

    private static void HandleInventoryChanged(InventoryChangedEvent evt)
    {
        var item = InventoryService.Instance?.GetItem(evt.InstanceId);
        if (item != null)
            Report(MissionObjectiveType.CollectEquipment, item.DefinitionId, 1, true);
    }

    private static void HandleOfflineRewardClaimed(OfflineRewardClaimedEvent evt)
    {
        Report(MissionObjectiveType.ClaimOfflineReward, string.Empty, 1, false);
    }

    private static void Report(
        MissionObjectiveType objectiveType,
        string targetId,
        double amount,
        bool isAbsoluteValue)
    {
        if (MissionSystem.Instance == null || amount <= 0)
            return;

        MissionSystem.Instance.ReportProgress(new MissionProgressSignal(
            objectiveType,
            targetId,
            amount,
            isAbsoluteValue));
    }
}
