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
    internal bool ShowingAchievements => selectedType == MissionType.Achievement;
    internal RectTransform AchievementsButton => achievementsButton?.transform as RectTransform;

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
        if (MissionSystem.Instance != null)
            MissionSystem.Instance.MissionsRefreshed += UpdateTitle;
        SelectType(defaultType);
    }

    protected override void OnRefresh()
    {
        if (missionList != null)
            missionList.Refresh();
    }

    protected override void OnClose()
    {
        if (MissionSystem.Instance != null)
            MissionSystem.Instance.MissionsRefreshed -= UpdateTitle;
    }

    private void OnDestroy()
    {
        OnClose();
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
        StyleTab(dailyButton, type == MissionType.Daily);
        StyleTab(weeklyButton, type == MissionType.Weekly);
        StyleTab(achievementsButton, type == MissionType.Achievement);
        StyleTab(milestonesButton, type == MissionType.Milestone);

        if (missionList != null)
            missionList.SetMissionType(type);
        UpdateTitle();

        if (dailySelected != null)
            dailySelected.SetActive(type == MissionType.Daily);

        if (weeklySelected != null)
            weeklySelected.SetActive(type == MissionType.Weekly);

        if (achievementsSelected != null)
            achievementsSelected.SetActive(type == MissionType.Achievement);

        if (milestonesSelected != null)
            milestonesSelected.SetActive(type == MissionType.Milestone);
    }

    private void UpdateTitle()
    {
        if (sectionTitleText == null) return;
        if (selectedType != MissionType.Weekly || MissionSystem.Instance?.Database == null)
        {
            sectionTitleText.text = GetTitle(selectedType);
            return;
        }
        var (completed, total, paid) = MissionSystem.Instance.WeeklyBonusStatus();
        string bonus = paid ? "recibidas" : "al completar";
        sectionTitleText.text = $"Semanales {completed}/{total} · +{MissionSystem.WeeklyBonusGems} gemas {bonus}";
    }

    private static void StyleTab(Button button, bool active)
    {
        if (button == null) return;
        button.image.color = active ? new Color32(255, 196, 71, 255) : new Color32(56, 89, 112, 255);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.color = active ? new Color32(20, 36, 54, 255) : new Color32(255, 241, 214, 255);
    }

    private static string GetTitle(MissionType type)
    {
        switch (type)
        {
            case MissionType.Daily:
                return "Misiones diarias";

            case MissionType.Weekly:
                return "Misiones semanales";

            case MissionType.Achievement:
                return "Logros";

            case MissionType.Milestone:
                return "Hitos";

            default:
                return "Misiones";
        }
    }
}
