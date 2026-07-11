using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class MissionListUI : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private MissionType missionType = MissionType.Daily;
    [SerializeField] private MissionEntryUI entryPrefab;
    [SerializeField] private Transform contentRoot;

    [Header("Debug")]
    [SerializeField] private bool logDebugInformation;

    private readonly List<MissionEntryUI> entries = new();

    private MissionSystem subscribedMissionSystem;
    private Coroutine initializationCoroutine;

    private void OnEnable()
    {
        initializationCoroutine = StartCoroutine(InitializeWhenReady());
    }

    private void OnDisable()
    {
        if (initializationCoroutine != null)
        {
            StopCoroutine(initializationCoroutine);
            initializationCoroutine = null;
        }

        Unsubscribe();
    }

    public void SetMissionType(MissionType type)
    {
        missionType = type;
        Rebuild();
    }

    public void Refresh()
    {
        if (entries.Count == 0)
        {
            Rebuild();
            return;
        }

        RefreshEntries();
    }

    public void Rebuild()
    {
        ClearEntries();

        if (!ValidateConfiguration())
            return;

        IReadOnlyList<MissionDefinition> missions =
            MissionSystem.Instance.GetMissionsByType(missionType);

        if (logDebugInformation)
        {
            Debug.Log(
                $"[MissionListUI] Rebuilding type '{missionType}'. " +
                $"Definitions found: {missions.Count}.",
                this);
        }

        for (int i = 0; i < missions.Count; i++)
        {
            MissionDefinition mission = missions[i];

            if (mission == null)
                continue;

            MissionEntryUI entry = Instantiate(entryPrefab, contentRoot);
            entry.name = $"MissionEntry_{mission.MissionId}";
            entry.gameObject.SetActive(true);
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

    private IEnumerator InitializeWhenReady()
    {
        while (MissionSystem.Instance == null)
            yield return null;

        Subscribe();
        Rebuild();

        initializationCoroutine = null;
    }

    private void Subscribe()
    {
        MissionSystem missionSystem = MissionSystem.Instance;

        if (missionSystem == null || subscribedMissionSystem == missionSystem)
            return;

        Unsubscribe();

        subscribedMissionSystem = missionSystem;
        subscribedMissionSystem.MissionsRefreshed += Refresh;
    }

    private void Unsubscribe()
    {
        if (subscribedMissionSystem == null)
            return;

        subscribedMissionSystem.MissionsRefreshed -= Refresh;
        subscribedMissionSystem = null;
    }

    private bool ValidateConfiguration()
    {
        if (MissionSystem.Instance == null)
        {
            Debug.LogWarning(
                "[MissionListUI] MissionSystem.Instance is null.",
                this);

            return false;
        }

        if (MissionSystem.Instance.Database == null)
        {
            Debug.LogWarning(
                "[MissionListUI] MissionSystem has no MissionDatabase assigned.",
                this);

            return false;
        }

        if (entryPrefab == null)
        {
            Debug.LogWarning(
                "[MissionListUI] Entry Prefab is not assigned.",
                this);

            return false;
        }

        if (contentRoot == null)
        {
            Debug.LogWarning(
                "[MissionListUI] Content Root is not assigned.",
                this);

            return false;
        }

        return true;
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
}