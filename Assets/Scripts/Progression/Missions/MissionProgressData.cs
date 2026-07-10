using System;

[Serializable]
public class MissionProgressData
{
    public string MissionId;
    public double CurrentAmount;
    public bool IsClaimed;
    public string LastResetKey;

    public MissionProgressData(string missionId, string resetKey)
    {
        MissionId = missionId;
        CurrentAmount = 0;
        IsClaimed = false;
        LastResetKey = resetKey;
    }
}
