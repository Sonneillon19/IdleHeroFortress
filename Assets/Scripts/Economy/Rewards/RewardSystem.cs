using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Economy.Rewards
{
    public sealed class RewardSystem : MonoBehaviour
    {
        public static RewardSystem Instance { get; private set; }

        [Header("Persistence")]
        [SerializeField] private bool saveAfterApply = true;

        public bool SaveAfterApply => saveAfterApply;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (transform.parent != null)
                transform.SetParent(null);

            DontDestroyOnLoad(gameObject);
        }

        public RewardBundle ApplyRewardDefinition(
            RewardDefinition definition,
            string source = "RewardDefinition",
            int multiplier = 1
        )
        {
            if (definition == null)
            {
                Debug.LogWarning("[RewardSystem] Cannot apply null RewardDefinition.");
                return null;
            }

            RewardBundle bundle = definition.BuildBundle(multiplier);
            ApplyRewardBundle(bundle, source, 1);
            return bundle;
        }

        public void ApplyRewardBundle(
            RewardBundle bundle,
            string source = "RewardBundle",
            int multiplier = 1
        )
        {
            if (bundle == null || !bundle.HasRewards)
                return;

            RewardBundle finalBundle = multiplier > 1
                ? bundle.WithMultiplier(multiplier)
                : bundle;

            foreach (RewardAmount reward in finalBundle.Rewards)
                ApplyReward(reward, source);

            EventBus.Publish(new RewardGrantedEvent(finalBundle, source, Mathf.Max(1, multiplier)));

            if (saveAfterApply && SaveManager.Instance != null)
                SaveManager.Instance.Save();
        }

        private void ApplyReward(RewardAmount reward, string source)
        {
            if (reward == null || !reward.IsValid)
                return;

            switch (reward.RewardType)
            {
                case RewardType.Resource:
                    ApplyResourceReward(reward, source);
                    break;

                default:
                    Debug.LogWarning($"[RewardSystem] Reward type not implemented yet: {reward.RewardType} | Source: {source}");
                    break;
            }
        }

        private static void ApplyResourceReward(RewardAmount reward, string source)
        {
            if (ResourceSystem.Instance == null)
            {
                Debug.LogError($"[RewardSystem] ResourceSystem.Instance is null. Could not grant {reward.Amount} {reward.ResourceType}. Source: {source}");
                return;
            }

            ResourceSystem.Instance.Add(reward.ResourceType, reward.Amount);
        }

        private void OnApplicationQuit()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
