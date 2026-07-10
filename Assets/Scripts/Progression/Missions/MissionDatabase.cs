using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Idle Hero Fortress/Missions/Mission Database", fileName = "MissionDatabase")]
public class MissionDatabase : ScriptableObject
{
    public List<MissionDefinition> Missions = new List<MissionDefinition>();

    public MissionDefinition GetById(string missionId)
    {
        if (string.IsNullOrWhiteSpace(missionId)) return null;

        for (int i = 0; i < Missions.Count; i++)
        {
            MissionDefinition mission = Missions[i];
            if (mission != null && mission.MissionId == missionId)
                return mission;
        }

        return null;
    }

    public List<MissionDefinition> GetByType(MissionType type)
    {
        List<MissionDefinition> result = new List<MissionDefinition>();

        for (int i = 0; i < Missions.Count; i++)
        {
            MissionDefinition mission = Missions[i];
            if (mission != null && mission.MissionType == type)
                result.Add(mission);
        }

        result.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
        return result;
    }
}
