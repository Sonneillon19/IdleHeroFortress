using System;
using System.Collections.Generic;
using UnityEngine;

public class MissionSystem : MonoBehaviour
{
    public static MissionSystem Instance { get; private set; }

    [Header("Database")]
    [SerializeField] private MissionDatabase missionDatabase;

    [Header("Debug")]
    [SerializeField] private bool logProgress;

    private readonly Dictionary<string, MissionProgressData> progressByMissionId = new Dictionary<string, MissionProgressData>();

    public event Action<MissionProgressChangedEvent> ProgressChanged;
    public event Action<MissionCompletedEvent> MissionCompleted;
    public event Action<MissionClaimedEvent> MissionClaimed;
    public event Action MissionsRefreshed;

    public MissionDatabase Database => missionDatabase;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        InitializeProgressIfNeeded();
        MissionsRefreshed?.Invoke();
    }

    public void SetDatabase(MissionDatabase database)
    {
        missionDatabase = database;
        InitializeProgressIfNeeded();
        MissionsRefreshed?.Invoke();
    }

    public IReadOnlyList<MissionDefinition> GetMissionsByType(MissionType type)
    {
        if (missionDatabase == null)
            return Array.Empty<MissionDefinition>();

        return missionDatabase.GetByType(type);
    }

    public MissionProgressData GetProgress(string missionId)
    {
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
            changedAnyMission = changedAnyMission || progress.CurrentAmount != previousAmount;

            MissionClaimState state = GetClaimState(mission);
            PublishProgressChanged(mission, progress, state);

            if (previousAmount < mission.RequiredAmount && progress.CurrentAmount >= mission.RequiredAmount)
                PublishMissionCompleted(mission.MissionId);

            if (logProgress)
                Debug.Log($"[MissionSystem] {mission.MissionId}: {progress.CurrentAmount}/{mission.RequiredAmount}");
        }

        if (!changedAnyMission)
            return;

        Save();
        MissionsRefreshed?.Invoke();
    }

    public bool ClaimMission(string missionId)
    {
        MissionDefinition mission = missionDatabase != null ? missionDatabase.GetById(missionId) : null;
        if (mission == null)
            return false;

        MissionProgressData progress = GetOrCreateProgress(mission);
        if (progress.IsClaimed || progress.CurrentAmount < mission.RequiredAmount)
            return false;

        ApplyRewards(mission);
        progress.IsClaimed = true;

        PublishProgressChanged(mission, progress, MissionClaimState.Claimed);
        PublishMissionClaimed(mission.MissionId);
        Save();
        MissionsRefreshed?.Invoke();

        return true;
    }

    public void ResetMissions(MissionResetType resetType)
    {
        if (missionDatabase == null)
            return;

        string resetKey = GetResetKey(resetType);

        for (int i = 0; i < missionDatabase.Missions.Count; i++)
        {
            MissionDefinition mission = missionDatabase.Missions[i];
            if (mission == null || mission.ResetType != resetType)
                continue;

            MissionProgressData progress = GetOrCreateProgress(mission);
            progress.CurrentAmount = 0;
            progress.IsClaimed = false;
            progress.LastResetKey = resetKey;

            PublishProgressChanged(mission, progress, MissionClaimState.InProgress);
        }

        Save();
        MissionsRefreshed?.Invoke();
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

        string dailyKey = GetResetKey(MissionResetType.Daily);
        string weeklyKey = GetResetKey(MissionResetType.Weekly);

        for (int i = 0; i < missionDatabase.Missions.Count; i++)
        {
            MissionDefinition mission = missionDatabase.Missions[i];
            if (mission == null || !mission.IsValid())
                continue;

            MissionProgressData progress = GetOrCreateProgress(mission);
            string expectedResetKey = mission.ResetType == MissionResetType.Weekly ? weeklyKey : dailyKey;

            if (mission.ResetType != MissionResetType.None && progress.LastResetKey != expectedResetKey)
            {
                progress.CurrentAmount = 0;
                progress.IsClaimed = false;
                progress.LastResetKey = expectedResetKey;
            }
        }
    }

    private MissionProgressData GetOrCreateProgress(MissionDefinition mission)
    {
        if (progressByMissionId.TryGetValue(mission.MissionId, out MissionProgressData progress))
            return progress;

        progress = new MissionProgressData(mission.MissionId, GetResetKey(mission.ResetType));
        progressByMissionId.Add(mission.MissionId, progress);
        return progress;
    }

    private bool CanReceiveProgress(MissionDefinition mission, MissionProgressSignal signal)
    {
        if (mission == null || !mission.IsValid())
            return false;

        if (mission.ObjectiveType != signal.ObjectiveType)
            return false;

        if (!string.IsNullOrWhiteSpace(mission.TargetId) && mission.TargetId != signal.TargetId)
            return false;

        return true;
    }

    private string GetResetKey(MissionResetType resetType)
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

    private void ApplyRewards(MissionDefinition mission)
    {
        // Sprint 19 will connect this payload to the existing Reward Framework.
        for (int i = 0; i < mission.Rewards.Count; i++)
        {
            MissionRewardEntry reward = mission.Rewards[i];
            Debug.Log($"[MissionSystem] Reward pending integration: {reward.Amount} {reward.ResourceId}");
        }
    }

    private void Save()
    {
        // Sprint 19 will connect progressByMissionId to SaveData through the existing Save Framework.
    }

    private void PublishProgressChanged(MissionDefinition mission, MissionProgressData progress, MissionClaimState state)
    {
        MissionProgressChangedEvent payload = new MissionProgressChangedEvent(
            mission.MissionId,
            progress.CurrentAmount,
            mission.RequiredAmount,
            state);

        ProgressChanged?.Invoke(payload);
        // EventBus bridge will be added in Sprint 19 using the project's current EventBus signature.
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
}
