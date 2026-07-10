using System;
using UnityEngine;

[Serializable]
public class MissionRewardEntry
{
    [Tooltip("Resource id used by the Resource/Reward framework. Examples: Gold, Gems.")]
    public string ResourceId = "Gold";

    [Min(0)]
    public double Amount = 0;
}
