public struct MissionProgressChangedEvent
{
    public string MissionId;
    public double CurrentAmount;
    public double RequiredAmount;
    public MissionClaimState State;

    public MissionProgressChangedEvent(string missionId, double currentAmount, double requiredAmount, MissionClaimState state)
    {
        MissionId = missionId;
        CurrentAmount = currentAmount;
        RequiredAmount = requiredAmount;
        State = state;
    }
}

public struct MissionCompletedEvent
{
    public string MissionId;

    public MissionCompletedEvent(string missionId)
    {
        MissionId = missionId;
    }
}

public struct MissionClaimedEvent
{
    public string MissionId;

    public MissionClaimedEvent(string missionId)
    {
        MissionId = missionId;
    }
}
