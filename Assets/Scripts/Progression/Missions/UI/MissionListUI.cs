using System.Collections.Generic;
using UnityEngine;

public class MissionListUI : MonoBehaviour
{
    [SerializeField] private MissionType missionType = MissionType.Daily;
    [SerializeField] private MissionEntryUI entryPrefab;
    [SerializeField] private Transform contentRoot;

    private readonly List<MissionEntryUI> entries = new List<MissionEntryUI>();

    private void OnEnable()
    {
        Subscribe();
        Rebuild();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public void SetMissionType(MissionType type)
    {
        if (missionType == type && entries.Count > 0)
        {
            RefreshEntries();
            return;
        }

        missionType = type;
        Rebuild();
    }

    public void Rebuild()
    {
        ClearEntries();

        if (MissionSystem.Instance == null || entryPrefab == null || contentRoot == null)
            return;

        IReadOnlyList<MissionDefinition> missions = MissionSystem.Instance.GetMissionsByType(missionType);
        for (int i = 0; i < missions.Count; i++)
        {
            MissionDefinition mission = missions[i];
            if (mission == null)
                continue;

            MissionEntryUI entry = Instantiate(entryPrefab, contentRoot);
            entry.name = $"MissionEntry_{mission.MissionId}";
            entry.Bind(mission);
            entries.Add(entry);
        }
    }

    public void RefreshEntries()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null)
                entries[i].Refresh();
        }
    }

    private void Subscribe()
    {
        if (MissionSystem.Instance == null)
            return;

        MissionSystem.Instance.MissionsRefreshed += RefreshEntries;
    }

    private void Unsubscribe()
    {
        if (MissionSystem.Instance == null)
            return;

        MissionSystem.Instance.MissionsRefreshed -= RefreshEntries;
    }

    private void ClearEntries()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i] != null)
                Destroy(entries[i].gameObject);
        }

        entries.Clear();
    }
    public void Refresh()
    {
        Rebuild();
    }
}
