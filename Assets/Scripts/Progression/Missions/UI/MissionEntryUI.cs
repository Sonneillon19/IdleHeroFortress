using TMPro;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;
using UnityEngine.UI;

public class MissionEntryUI : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text rewardText;
    [SerializeField] private TMP_Text claimButtonText;

    [Header("Progress")]
    [SerializeField] private Slider progressSlider;

    [Header("Actions")]
    [SerializeField] private Button claimButton;

    [Header("State")]
    [SerializeField] private GameObject completedIndicator;
    [SerializeField] private GameObject claimedIndicator;

    private MissionDefinition mission;

    private void Awake()
    {
        if (claimButton != null)
            claimButton.onClick.AddListener(HandleClaimClicked);
    }

    private void OnDestroy()
    {
        if (claimButton != null)
            claimButton.onClick.RemoveListener(HandleClaimClicked);
    }

    public void Bind(MissionDefinition definition)
    {
        mission = definition;
        Refresh();
    }

    public void Refresh()
    {
        if (mission == null || MissionSystem.Instance == null)
            return;

        MissionProgressData progress = MissionSystem.Instance.GetProgress(mission.MissionId);
        MissionClaimState state = MissionSystem.Instance.GetClaimState(mission);
        double current = progress != null ? progress.CurrentAmount : 0;

        if (titleText != null)
            titleText.text = mission.DisplayName;

        if (descriptionText != null)
            descriptionText.text = mission.Description;

        if (progressText != null)
            progressText.text = MissionRequirementFormatter.Format(mission, progress);

        if (rewardText != null)
            rewardText.text = FormatRewards(mission);

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = mission.RequiredAmount <= 0
                ? 0f
                : Mathf.Clamp01((float)(current / mission.RequiredAmount));
            if (mission.ObjectiveType == MissionObjectiveType.MaxRosterLevel && current < 1 &&
                IdleHeroFortress.Managers.SaveManager.Instance?.CurrentSave?.ActiveTerritoryId == mission.TargetId)
            {
                var (count, total) = MissionSystem.Instance.CountMaxLevels();
                progressSlider.value = total > 0 ? (float)count / total : 0f;
            }
        }

        bool canClaim = state == MissionClaimState.Completed;
        if (claimButton != null)
        {
            claimButton.interactable = canClaim;
            if (claimButton.image != null)
                claimButton.image.color = canClaim ? new Color32(255, 196, 71, 255) : new Color32(38, 67, 87, 255);
        }

        if (claimButtonText != null)
        {
            claimButtonText.text = state == MissionClaimState.Claimed
                ? "Reclamada"
                : canClaim ? "Reclamar" : "En progreso";
            claimButtonText.color = canClaim ? new Color32(20, 36, 54, 255) : new Color32(255, 241, 214, 255);
        }

        if (completedIndicator != null)
            completedIndicator.SetActive(state == MissionClaimState.Completed);

        if (claimedIndicator != null)
            claimedIndicator.SetActive(state == MissionClaimState.Claimed);
    }

    private void HandleClaimClicked()
    {
        if (mission == null || MissionSystem.Instance == null)
            return;

        MissionSystem.Instance.ClaimMission(mission.MissionId);
    }

    private static string FormatRewards(MissionDefinition definition)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        if (definition.HeroReward != null)
        {
            var hero = definition.HeroReward;
            bool duplicate = SaveManager.Instance?.CurrentSave?.UnlockedHeroes.Contains(hero.HeroId) == true &&
                MissionSystem.Instance.GetClaimState(definition) != MissionClaimState.Claimed;
            if (!duplicate) builder.Append($"Héroe: {RarityPalette.HeroName(hero)}");
            else if (hero.CurrentRarity == HeroRarity.Prismatic) builder.Append($"{HeroDefinition.MaxRarityCompensation} gemas");
            else builder.Append($"1 pieza de {RarityPalette.HeroName(hero)}");
        }
        if (definition.Rewards == null || definition.Rewards.Count == 0)
            return builder.Length == 0 ? "Sin recompensa" : builder.ToString();
        for (int i = 0; i < definition.Rewards.Count; i++)
        {
            MissionRewardEntry reward = definition.Rewards[i];
            if (reward == null)
                continue;

            if (builder.Length > 0)
                builder.Append("  •  ");

            builder.Append(ResourceAmountFormatter.FormatAmount(Mathf.RoundToInt((float)reward.Amount)));
            builder.Append(' ');
            builder.Append(reward.ResourceId switch
            {
                "Gold" => "oro",
                "ForgeDust" => "polvo de forja",
                "Gems" => "gemas",
                _ => reward.ResourceId
            });
        }

        return builder.ToString();
    }
}
