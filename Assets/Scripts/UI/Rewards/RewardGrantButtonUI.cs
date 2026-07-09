using IdleHeroFortress.Economy.Rewards;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Rewards
{
    /// <summary>
    /// Optional helper for quick testing and future reward buttons.
    /// Attach to a UI Button and assign a RewardDefinition.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class RewardGrantButtonUI : MonoBehaviour
    {
        [SerializeField] private RewardDefinition rewardDefinition;
        [SerializeField] private string rewardSource = "RewardButton";
        [SerializeField] private int rewardMultiplier = 1;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(HandleClicked);
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClicked);
        }

        private void HandleClicked()
        {
            if (RewardSystem.Instance == null)
            {
                Debug.LogError("[RewardGrantButtonUI] RewardSystem.Instance is null.");
                return;
            }

            RewardSystem.Instance.ApplyRewardDefinition(
                rewardDefinition,
                rewardSource,
                rewardMultiplier
            );
        }
    }
}
