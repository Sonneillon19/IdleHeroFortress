using System;
using IdleHeroFortress.Progression.Territories;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Territories
{
    public sealed class TerritorySelectionEntryUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text unlockRequirementText;
        [SerializeField] private Button travelButton;
        [SerializeField] private TMP_Text travelButtonText;

        private TerritoryDefinition territory;
        private Action<string> travelRequested;

        private void Awake()
        {
            travelButton?.onClick.AddListener(HandleTravelClicked);
        }

        public void Bind(TerritoryDefinition definition, Action<string> onTravelRequested)
        {
            territory = definition;
            travelRequested = onTravelRequested;

            if (iconImage != null)
            {
                iconImage.sprite = territory != null ? territory.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (nameText != null)
                nameText.text = territory != null ? territory.DisplayName : "Invalid Territory";

            if (descriptionText != null)
                descriptionText.text = territory != null ? territory.Description : string.Empty;

            RefreshState();
        }

        public void RefreshState()
        {
            TerritoryManager manager = TerritoryManager.Instance;
            bool valid = territory != null && manager != null && manager.IsReady;
            bool unlocked = valid && manager.IsUnlocked(territory.TerritoryId);
            bool active = valid && manager.ActiveTerritory == territory;
            var progress = valid ? manager.GetProgress(territory.TerritoryId) : null;

            if (progressText != null)
                progressText.text = progress == null
                    ? "Current Wave: 0   |   Highest Wave: 0"
                    : $"Current Wave: {progress.CurrentWave:N0}   |   Highest Wave: {progress.HighestWaveReached:N0}";

            if (statusText != null)
                statusText.text = active ? "ACTIVO" : unlocked ? "DISPONIBLE" : "BLOQUEADO";

            if (unlockRequirementText != null)
            {
                unlockRequirementText.gameObject.SetActive(!unlocked);
                unlockRequirementText.text = !unlocked
                    ? BuildUnlockSummary(territory)
                    : string.Empty;
            }

            bool canTravel = unlocked && !active;
            if (travelButton != null)
            {
                travelButton.interactable = canTravel;
                if (travelButton.image != null)
                    travelButton.image.color = canTravel ? new Color32(255, 197, 94, 255) : new Color32(60, 84, 102, 255);
            }

            if (travelButtonText != null)
            {
                travelButtonText.text = active ? "Aquí" : unlocked ? "Viajar" : "Bloqueado";
                travelButtonText.color = canTravel ? new Color32(45, 35, 24, 255) : new Color32(255, 240, 212, 255);
            }
        }

        private void HandleTravelClicked()
        {
            if (territory != null)
                travelRequested?.Invoke(territory.TerritoryId);
        }

        private static string BuildUnlockSummary(TerritoryDefinition definition)
        {
            if (definition == null)
                return "Unavailable";

            if (definition.StartsUnlocked)
                return "Available from the beginning";

            if (definition.UnlockConditions == null || definition.UnlockConditions.Count == 0)
                return "Unlock conditions have not been configured";

            TerritoryUnlockCondition condition = definition.UnlockConditions[0];
            if (condition == null)
                return "Complete the territory unlock requirements";

            return condition.ConditionType switch
            {
                TerritoryUnlockConditionType.ReachWaveInTerritory => $"Reach wave {condition.RequiredAmount:N0} in {condition.TargetId}",
                TerritoryUnlockConditionType.HeroUnlocked => $"Unlock hero: {condition.TargetId}",
                TerritoryUnlockConditionType.FortressRating => $"Reach Fortress Rating {condition.RequiredAmount:N0}",
                TerritoryUnlockConditionType.MissionClaimed => $"Claim mission: {condition.TargetId}",
                TerritoryUnlockConditionType.ResourceAmount => $"Own {condition.RequiredAmount:N0} {condition.ResourceType}",
                TerritoryUnlockConditionType.ProgressFlag => $"Complete requirement: {condition.TargetId}",
                _ => "Complete the territory unlock requirements"
            };
        }
    }
}
