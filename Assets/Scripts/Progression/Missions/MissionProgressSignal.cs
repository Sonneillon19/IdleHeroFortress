using System;

[Serializable]
public struct MissionProgressSignal
{
    public MissionObjectiveType ObjectiveType;
    public string TargetId;
    public double Amount;
    public bool IsAbsoluteValue;

    public MissionProgressSignal(MissionObjectiveType objectiveType, string targetId, double amount, bool isAbsoluteValue = false)
    {
        ObjectiveType = objectiveType;
        TargetId = targetId;
        Amount = amount;
        IsAbsoluteValue = isAbsoluteValue;
    }
}
