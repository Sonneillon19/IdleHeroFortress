using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Idle Hero Fortress/Missions/Mission Definition", fileName = "MissionDefinition")]
public class MissionDefinition : ScriptableObject
{
    [Header("Identity")]
    public string MissionId;
    public string DisplayName;
    [TextArea(2, 4)] public string Description;

    [Header("Classification")]
    public MissionType MissionType = MissionType.Daily;
    public MissionResetType ResetType = MissionResetType.Daily;
    public int SortOrder = 0;

    [Header("Objective")]
    public MissionObjectiveType ObjectiveType = MissionObjectiveType.KillEnemies;
    [Tooltip("Optional filter. Examples: Gold, Mine, Knight, Enemy_Normal. Leave empty when the mission accepts any target.")]
    public string TargetId;
    [Min(1)] public double RequiredAmount = 1;

    [Header("Availability")]
    public bool StartsUnlocked = true;
    public int RequiredFortressRating = 0;

    [Header("Rewards")]
    public IdleHeroFortress.Characters.HeroDefinition HeroReward;
    public List<MissionRewardEntry> Rewards = new List<MissionRewardEntry>();

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(MissionId) && RequiredAmount > 0;
    }
}
