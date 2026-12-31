using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Economy.Rewards;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Progression;
using UnityEngine;

public sealed class MissionSystem : MonoBehaviour
{
    public static MissionSystem Instance { get; private set; }

    [Header("Database")]
    [SerializeField] private MissionDatabase missionDatabase;
    [SerializeField] private HeroDatabase heroDatabase;

    [Header("Persistence")]
    [SerializeField] private bool saveAfterProgressChange = true;

    [Header("Debug")]
    [SerializeField] private bool logProgress;

    private readonly Dictionary<string, MissionProgressData> progressByMissionId = new();
    private SaveData initializedSave;
    private DateTime lastResetCheck;

    public event Action<MissionProgressChangedEvent> ProgressChanged;
    public event Action<MissionCompletedEvent> MissionCompleted;
    public event Action<MissionClaimedEvent> MissionClaimed;
    public event Action MissionsRefreshed;

    public MissionDatabase Database => missionDatabase;
    internal const int WeeklyBonusGems = 30;

    internal (int completed, int total, bool paid) WeeklyBonusStatus()
    {
        int completed = 0;
        int total = 0;
        foreach (var mission in missionDatabase.Missions)
        {
            if (mission == null || mission.MissionType != MissionType.Weekly || !mission.IsValid()) continue;
            total++;
            if (progressByMissionId.TryGetValue(mission.MissionId, out var progress) &&
                progress.CurrentAmount >= mission.RequiredAmount)
                completed++;
        }
        return (completed, total, initializedSave?.WeeklyBonusKey == GetResetKey(MissionResetType.Weekly));
    }

    private void CheckWeeklyBonus()
    {
        var save = initializedSave;
        if (save == null || save.WeeklyBonusKey == GetResetKey(MissionResetType.Weekly)) return;
        var (completed, total, _) = WeeklyBonusStatus();
        if (total == 0 || completed != total || save.Gems > int.MaxValue - WeeklyBonusGems) return;

        int previous = save.Gems;
        string previousKey = save.WeeklyBonusKey;
        save.WeeklyBonusKey = GetResetKey(MissionResetType.Weekly);
        save.SetResourceAmount(ResourceType.Gems, previous + WeeklyBonusGems);
        if (!SaveManager.Instance.TrySave(logSuccess: false))
        {
            save.WeeklyBonusKey = previousKey;
            save.SetResourceAmount(ResourceType.Gems, previous);
            return;
        }
        ResourceSystem.Instance?.PublishResourceChanged(ResourceType.Gems, previous, save.Gems);
    }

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
        InitializeProgressIfNeeded();
        CheckLevelMilestone();
        MissionsRefreshed?.Invoke();
    }

    internal void CheckLevelMilestone()
    {
        var save = SaveManager.Instance?.CurrentSave;
        if (string.IsNullOrEmpty(save?.ActiveTerritoryId)) return;
        var (current, total) = CountMaxLevels();
        if (total > 0 && current == total)
            ReportProgress(new MissionProgressSignal(MissionObjectiveType.MaxRosterLevel, save.ActiveTerritoryId, 1, true));
    }

    internal (int current, int total) CountMaxLevels()
    {
        var save = SaveManager.Instance?.CurrentSave;
        var producers = ProducerSystem.Instance?.Database;
        if (save == null || heroDatabase == null || producers == null) return (0, 0);
        int current = 0;
        int total = 0;
        foreach (var hero in heroDatabase.Heroes)
        {
            if (hero == null || !hero.IsCollectible) continue;
            total++;
            if (save.UnlockedHeroes.Contains(hero.HeroId) &&
                save.FindHeroProgress(hero.HeroId)?.Level >= UpgradeBatch.MaxCharacterLevel)
                current++;
        }
        foreach (var miner in producers.Producers)
        {
            if (miner == null || miner.BuildingId != "mine") continue;
            total++;
            var state = save.GetProducerProgress(miner.ProducerId);
            if (state != null && state.IsUnlocked && state.Level >= UpgradeBatch.MaxCharacterLevel)
                current++;
        }
        return (current, total);
    }

    public void SetDatabase(MissionDatabase database)
    {
        missionDatabase = database;
        initializedSave = null;
        progressByMissionId.Clear();
        InitializeProgressIfNeeded();
        MissionsRefreshed?.Invoke();
    }

    public IReadOnlyList<MissionDefinition> GetMissionsByType(MissionType type)
    {
        InitializeProgressIfNeeded();

        if (missionDatabase == null)
            return Array.Empty<MissionDefinition>();

        return missionDatabase.GetByType(type);
    }

    public MissionProgressData GetProgress(string missionId)
    {
        InitializeProgressIfNeeded();

        if (string.IsNullOrWhiteSpace(missionId))
            return null;

        progressByMissionId.TryGetValue(missionId, out MissionProgressData progress);
        return progress;
    }

    public MissionClaimState GetClaimState(MissionDefinition mission)
    {
        if (mission == null || !mission.IsValid())
            return MissionClaimState.Locked;

        MissionProgressData progress = GetOrCreateProgress(mission);

        if (progress.IsClaimed)
            return MissionClaimState.Claimed;

        return progress.CurrentAmount >= mission.RequiredAmount
            ? MissionClaimState.Completed
            : MissionClaimState.InProgress;
    }

    public void ReportProgress(MissionProgressSignal signal)
    {
        if (missionDatabase == null || signal.Amount <= 0)
            return;

        InitializeProgressIfNeeded();
        bool changedAnyMission = false;

        for (int i = 0; i < missionDatabase.Missions.Count; i++)
        {
            MissionDefinition mission = missionDatabase.Missions[i];
            if (!CanReceiveProgress(mission, signal))
                continue;

            MissionProgressData progress = GetOrCreateProgress(mission);
            if (progress.IsClaimed || progress.CurrentAmount >= mission.RequiredAmount)
                continue;

            double previousAmount = progress.CurrentAmount;
            progress.CurrentAmount = signal.IsAbsoluteValue
                ? Math.Max(progress.CurrentAmount, signal.Amount)
                : progress.CurrentAmount + signal.Amount;

            progress.CurrentAmount = Math.Min(progress.CurrentAmount, mission.RequiredAmount);

            if (Math.Abs(progress.CurrentAmount - previousAmount) < double.Epsilon)
                continue;

            changedAnyMission = true;
            MissionClaimState state = GetClaimState(mission);
            PublishProgressChanged(mission, progress, state);

            if (previousAmount < mission.RequiredAmount && progress.CurrentAmount >= mission.RequiredAmount)
                PublishMissionCompleted(mission.MissionId);

            if (logProgress)
                Debug.Log($"[MissionSystem] {mission.MissionId}: {progress.CurrentAmount}/{mission.RequiredAmount}");
        }

        if (!changedAnyMission)
            return;

        CheckWeeklyBonus();
        SaveProgress();
        MissionsRefreshed?.Invoke();
    }

    public bool ClaimMission(string missionId)
    {
        InitializeProgressIfNeeded();

        MissionDefinition mission = missionDatabase != null ? missionDatabase.GetById(missionId) : null;
        if (mission == null)
            return false;

        MissionProgressData progress = GetOrCreateProgress(mission);
        if (progress.IsClaimed || progress.CurrentAmount < mission.RequiredAmount)
            return false;

        if (!TryApplyRewards(mission))
            return false;

        progress.IsClaimed = true;
        if (mission.HeroReward != null)
        {
            SaveData save = GetSaveData();
            int gems = save.Gems;
            mission.HeroReward.GrantReward(save);
            if (save.Gems != gems)
                ResourceSystem.Instance?.PublishResourceChanged(ResourceType.Gems, gems, save.Gems);
            EventBus.Publish(new HeroStateChangedEvent(mission.HeroReward.HeroId, HeroStateChangeReason.Reward));
        }

        PublishProgressChanged(mission, progress, MissionClaimState.Claimed);
        PublishMissionClaimed(mission.MissionId);
        SaveProgress(force: true);
        MissionsRefreshed?.Invoke();

        return true;
    }

    public void ResetMissions(MissionResetType resetType)
    {
        if (missionDatabase == null)
            return;

        InitializeProgressIfNeeded();
        string resetKey = GetResetKey(resetType);
        bool changed = false;

        for (int i = 0; i < missionDatabase.Missions.Count; i++)
        {
            MissionDefinition mission = missionDatabase.Missions[i];
            if (mission == null || mission.ResetType != resetType)
                continue;

            MissionProgressData progress = GetOrCreateProgress(mission);
            progress.CurrentAmount = 0;
            progress.IsClaimed = false;
            progress.LastResetKey = resetKey;
            changed = true;

            PublishProgressChanged(mission, progress, MissionClaimState.InProgress);
        }

        if (changed)
            SaveProgress(force: true);

        MissionsRefreshed?.Invoke();
    }


    public bool DebugSetMissionProgress(string missionId, double amount)
    {
        InitializeProgressIfNeeded();
        MissionDefinition mission = missionDatabase != null ? missionDatabase.GetById(missionId) : null;
        if (mission == null)
            return false;

        MissionProgressData progress = GetOrCreateProgress(mission);
        double previousAmount = progress.CurrentAmount;
        progress.CurrentAmount = Math.Max(0d, Math.Min(amount, mission.RequiredAmount));
        progress.IsClaimed = false;

        MissionClaimState state = GetClaimState(mission);
        PublishProgressChanged(mission, progress, state);
        if (previousAmount < mission.RequiredAmount && progress.CurrentAmount >= mission.RequiredAmount)
            PublishMissionCompleted(mission.MissionId);

        CheckWeeklyBonus();
        SaveProgress(force: true);
        MissionsRefreshed?.Invoke();
        return true;
    }

    public bool DebugResetMission(string missionId)
    {
        InitializeProgressIfNeeded();
        MissionDefinition mission = missionDatabase != null ? missionDatabase.GetById(missionId) : null;
        if (mission == null)
            return false;

        MissionProgressData progress = GetOrCreateProgress(mission);
        progress.CurrentAmount = 0d;
        progress.IsClaimed = false;
        progress.LastResetKey = mission.ResetType == MissionResetType.None ? "none" : GetResetKey(mission.ResetType);
        PublishProgressChanged(mission, progress, MissionClaimState.InProgress);
        SaveProgress(force: true);
        MissionsRefreshed?.Invoke();
        return true;
    }

    public void Refresh()
    {
        InitializeProgressIfNeeded();
        MissionsRefreshed?.Invoke();
    }

    private void InitializeProgressIfNeeded()
    {
        if (missionDatabase == null)
            return;

        DateTime today = DateTime.UtcNow.Date;
        if (initializedSave != null && initializedSave == SaveManager.Instance?.CurrentSave && lastResetCheck == today)
            return;

        SaveData saveData = GetSaveData();
        if (saveData == null)
            return;

        progressByMissionId.Clear();

        for (int i = saveData.MissionProgress.Count - 1; i >= 0; i--)
        {
            MissionProgressData savedProgress = saveData.MissionProgress[i];

            if (savedProgress == null || string.IsNullOrWhiteSpace(savedProgress.MissionId))
            {
                saveData.MissionProgress.RemoveAt(i);
                continue;
            }

            if (progressByMissionId.ContainsKey(savedProgress.MissionId))
            {
                saveData.MissionProgress.RemoveAt(i);
                continue;
            }

            progressByMissionId.Add(savedProgress.MissionId, savedProgress);
        }

        string dailyKey = GetResetKey(MissionResetType.Daily);
        string weeklyKey = GetResetKey(MissionResetType.Weekly);
        bool changed = false;

        for (int i = 0; i < missionDatabase.Missions.Count; i++)
        {
            MissionDefinition mission = missionDatabase.Missions[i];
            if (mission == null || !mission.IsValid())
                continue;

            MissionProgressData progress = GetOrCreateProgressInternal(mission, saveData);
            if (mission.ResetType == MissionResetType.None && mission.ObjectiveType == MissionObjectiveType.CollectEquipment &&
                progress.CurrentAmount < 1 && saveData.Equipment.Inventory.Exists(item =>
                    string.Equals(item.DefinitionId, mission.TargetId, StringComparison.OrdinalIgnoreCase)))
            {
                progress.CurrentAmount = 1;
                changed = true;
            }
            if (mission.ResetType == MissionResetType.None && mission.ObjectiveType == MissionObjectiveType.ReachWave)
            {
                foreach (TerritoryProgressData territory in saveData.TerritoryProgress)
                {
                    if (territory == null) continue;
                    if (!string.IsNullOrEmpty(mission.TargetId) &&
                        !string.Equals(mission.TargetId, territory.TerritoryId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    double best = Math.Min(mission.RequiredAmount, territory.HighestWaveReached);
                    if (best <= progress.CurrentAmount) continue;
                    progress.CurrentAmount = best;
                    changed = true;
                }
            }
            string expectedResetKey = mission.ResetType switch
            {
                MissionResetType.Daily => dailyKey,
                MissionResetType.Weekly => weeklyKey,
                _ => "none"
            };

            if (mission.ResetType != MissionResetType.None && progress.LastResetKey != expectedResetKey)
            {
                progress.CurrentAmount = 0;
                progress.IsClaimed = false;
                progress.LastResetKey = expectedResetKey;
                changed = true;
            }
        }

        initializedSave = saveData;
        lastResetCheck = today;

        CheckWeeklyBonus();
        if (changed)
            SaveProgress(force: true);
    }

    private MissionProgressData GetOrCreateProgress(MissionDefinition mission)
    {
        InitializeProgressIfNeeded();

        if (progressByMissionId.TryGetValue(mission.MissionId, out MissionProgressData progress))
            return progress;

        SaveData saveData = GetSaveData();
        return GetOrCreateProgressInternal(mission, saveData);
    }

    private MissionProgressData GetOrCreateProgressInternal(MissionDefinition mission, SaveData saveData)
    {
        if (progressByMissionId.TryGetValue(mission.MissionId, out MissionProgressData progress))
            return progress;

        progress = new MissionProgressData(mission.MissionId, GetResetKey(mission.ResetType));
        progressByMissionId.Add(mission.MissionId, progress);
        saveData?.MissionProgress.Add(progress);
        return progress;
    }

    private static SaveData GetSaveData()
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogError("[MissionSystem] SaveManager.Instance is null.");
            return null;
        }

        if (SaveManager.Instance.CurrentSave == null)
            SaveManager.Instance.CreateNewSave();

        SaveManager.Instance.CurrentSave.EnsureDefaults();
        return SaveManager.Instance.CurrentSave;
    }

    private bool CanReceiveProgress(MissionDefinition mission, MissionProgressSignal signal)
    {
        if (mission == null || !mission.IsValid())
            return false;

        if (mission.ObjectiveType != signal.ObjectiveType)
            return false;

        return string.IsNullOrWhiteSpace(mission.TargetId) ||
               string.Equals(mission.TargetId, signal.TargetId, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetResetKey(MissionResetType resetType)
    {
        DateTime utcNow = DateTime.UtcNow;

        if (resetType == MissionResetType.Weekly)
        {
            int diff = (7 + (utcNow.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime monday = utcNow.Date.AddDays(-diff);
            return monday.ToString("yyyyMMdd");
        }

        if (resetType == MissionResetType.Daily)
            return utcNow.ToString("yyyyMMdd");

        return "none";
    }

    private static bool TryApplyRewards(MissionDefinition mission)
    {
        if (mission.HeroReward != null && (string.IsNullOrWhiteSpace(mission.HeroReward.HeroId) || GetSaveData() == null))
            return false;

        if (mission.HeroReward != null && mission.Rewards.Count == 0)
            return true;

        if (RewardSystem.Instance == null)
        {
            Debug.LogError("[MissionSystem] RewardSystem.Instance is null. Mission was not claimed.");
            return false;
        }

        RewardBundle bundle = new RewardBundle(mission.MissionId, mission.DisplayName);

        for (int i = 0; i < mission.Rewards.Count; i++)
        {
            MissionRewardEntry reward = mission.Rewards[i];
            if (reward == null || reward.Amount <= 0)
                continue;

            if (!Enum.TryParse(reward.ResourceId, true, out ResourceType resourceType))
            {
                Debug.LogWarning($"[MissionSystem] Invalid resource id '{reward.ResourceId}' in mission '{mission.MissionId}'.");
                return false;
            }

            int amount = Mathf.RoundToInt((float)reward.Amount);
            if (amount <= 0)
                continue;

            bundle.AddReward(new RewardAmount(RewardType.Resource, resourceType, string.Empty, amount));
        }

        if (!bundle.HasRewards)
        {
            Debug.LogWarning($"[MissionSystem] Mission '{mission.MissionId}' has no valid rewards.");
            return false;
        }

        RewardSystem.Instance.ApplyRewardBundle(bundle, $"Mission:{mission.MissionId}");
        return true;
    }

    private void SaveProgress(bool force = false, bool logUnavailable = true)
    {
        if (!force && !saveAfterProgressChange)
            return;

        SaveManager saveManager = SaveManager.Instance;

        if (saveManager == null)
        {
            if (logUnavailable && !SaveManager.IsApplicationQuitting)
                Debug.LogWarning("[MissionSystem] Mission progress could not be saved because SaveManager is unavailable.");

            return;
        }

        saveManager.TrySave(logSuccess: !SaveManager.IsApplicationQuitting);
    }

    private void PublishProgressChanged(MissionDefinition mission, MissionProgressData progress, MissionClaimState state)
    {
        MissionProgressChangedEvent payload = new MissionProgressChangedEvent(
            mission.MissionId,
            progress.CurrentAmount,
            mission.RequiredAmount,
            state);

        ProgressChanged?.Invoke(payload);
    }

    private void PublishMissionCompleted(string missionId)
    {
        MissionCompletedEvent payload = new MissionCompletedEvent(missionId);
        MissionCompleted?.Invoke(payload);
    }

    private void PublishMissionClaimed(string missionId)
    {
        MissionClaimedEvent payload = new MissionClaimedEvent(missionId);
        MissionClaimed?.Invoke(payload);
    }

    private void OnApplicationQuit()
    {
        SaveProgress(force: true, logUnavailable: false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
