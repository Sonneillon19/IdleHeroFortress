using UnityEngine;

public class MissionDebugReporter : MonoBehaviour
{
    [Header("Signal")]
    [SerializeField] private MissionObjectiveType objectiveType = MissionObjectiveType.KillEnemies;
    [SerializeField] private string targetId;
    [SerializeField] private double amount = 1;
    [SerializeField] private bool absoluteValue;

    [ContextMenu("Report Test Progress")]
    public void ReportTestProgress()
    {
        if (MissionSystem.Instance == null)
        {
            Debug.LogWarning("[MissionDebugReporter] MissionSystem.Instance is missing.");
            return;
        }

        MissionProgressSignal signal = new MissionProgressSignal(
            objectiveType,
            targetId,
            amount,
            absoluteValue);

        MissionSystem.Instance.ReportProgress(signal);
    }

    [ContextMenu("Reset Daily Missions")]
    public void ResetDaily()
    {
        MissionSystem.Instance?.ResetMissions(MissionResetType.Daily);
    }

    [ContextMenu("Reset Weekly Missions")]
    public void ResetWeekly()
    {
        MissionSystem.Instance?.ResetMissions(MissionResetType.Weekly);
    }
}
