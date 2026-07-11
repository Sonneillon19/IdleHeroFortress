using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MissionScreenUI : UIScreen
{
    [Header("Content")]
    [SerializeField] private MissionListUI missionList;
    [SerializeField] private TMP_Text sectionTitleText;

    [Header("Tabs")]
    [SerializeField] private Button dailyButton;
    [SerializeField] private Button weeklyButton;
    [SerializeField] private Button achievementsButton;
    [SerializeField] private Button milestonesButton;

    [Header("Optional Tab Selected States")]
    [SerializeField] private GameObject dailySelected;
    [SerializeField] private GameObject weeklySelected;
    [SerializeField] private GameObject achievementsSelected;
    [SerializeField] private GameObject milestonesSelected;

    [Header("Behavior")]
    [SerializeField] private MissionType defaultType = MissionType.Daily;

    private MissionType selectedType;

    protected override void OnInitialize()
    {
        if (dailyButton != null)
            dailyButton.onClick.AddListener(ShowDaily);

        if (weeklyButton != null)
            weeklyButton.onClick.AddListener(ShowWeekly);

        if (achievementsButton != null)
            achievementsButton.onClick.AddListener(ShowAchievements);

        if (milestonesButton != null)
            milestonesButton.onClick.AddListener(ShowMilestones);
    }

    protected override void OnOpen()
    {
        SelectType(defaultType);
    }

    protected override void OnRefresh()
    {
        if (missionList != null)
            missionList.Refresh();
    }

    protected override void OnClose()
    {
        // Reservado para animaciones, popups internos o limpieza futura.
    }

    private void OnDestroy()
    {
        if (dailyButton != null)
            dailyButton.onClick.RemoveListener(ShowDaily);

        if (weeklyButton != null)
            weeklyButton.onClick.RemoveListener(ShowWeekly);

        if (achievementsButton != null)
            achievementsButton.onClick.RemoveListener(ShowAchievements);

        if (milestonesButton != null)
            milestonesButton.onClick.RemoveListener(ShowMilestones);
    }

    public void ShowDaily()
    {
        SelectType(MissionType.Daily);
    }

    public void ShowWeekly()
    {
        SelectType(MissionType.Weekly);
    }

    public void ShowAchievements()
    {
        SelectType(MissionType.Achievement);
    }

    public void ShowMilestones()
    {
        SelectType(MissionType.Milestone);
    }

    public void SelectType(MissionType type)
    {
        selectedType = type;

        if (sectionTitleText != null)
            sectionTitleText.text = GetTitle(type);

        if (missionList != null)
            missionList.SetMissionType(type);

        if (dailySelected != null)
            dailySelected.SetActive(type == MissionType.Daily);

        if (weeklySelected != null)
            weeklySelected.SetActive(type == MissionType.Weekly);

        if (achievementsSelected != null)
            achievementsSelected.SetActive(type == MissionType.Achievement);

        if (milestonesSelected != null)
            milestonesSelected.SetActive(type == MissionType.Milestone);
    }

    private static string GetTitle(MissionType type)
    {
        switch (type)
        {
            case MissionType.Daily:
                return "Daily Missions";

            case MissionType.Weekly:
                return "Weekly Missions";

            case MissionType.Achievement:
                return "Achievements";

            case MissionType.Milestone:
                return "Milestones";

            default:
                return "Missions";
        }
    }
}