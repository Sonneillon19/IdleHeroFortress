using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperMissionRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button completeButton;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button resetButton;

        private MissionDefinition mission;
        private Action<string, MissionDeveloperOperation> callback;

        public void Bind(MissionDefinition definition, Action<string, MissionDeveloperOperation> operationCallback)
        {
            mission = definition;
            callback = operationCallback;
            completeButton?.onClick.RemoveAllListeners();
            claimButton?.onClick.RemoveAllListeners();
            resetButton?.onClick.RemoveAllListeners();
            completeButton?.onClick.AddListener(() => Invoke(MissionDeveloperOperation.Complete));
            claimButton?.onClick.AddListener(() => Invoke(MissionDeveloperOperation.Claim));
            resetButton?.onClick.AddListener(() => Invoke(MissionDeveloperOperation.Reset));
            RefreshState();
        }

        public void RefreshState()
        {
            if (summaryText == null) return;
            if (mission == null) { summaryText.text = "Missing mission"; return; }
            MissionSystem system = MissionSystem.Instance;
            MissionProgressData progress = system?.GetProgress(mission.MissionId);
            MissionClaimState state = system != null ? system.GetClaimState(mission) : MissionClaimState.Locked;
            double current = progress?.CurrentAmount ?? 0d;
            summaryText.text = $"{mission.DisplayName}\n{current:0}/{mission.RequiredAmount:0} · {state}";
        }

        private void Invoke(MissionDeveloperOperation operation) => callback?.Invoke(mission?.MissionId, operation);
    }

    public enum MissionDeveloperOperation
    {
        Complete,
        Claim,
        Reset
    }
}
