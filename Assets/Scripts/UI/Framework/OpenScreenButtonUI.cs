using IdleHeroFortress.DeveloperTools;
using IdleHeroFortress.UI.DeveloperTools;
using IdleHeroFortress.UI.Meta;
using IdleHeroFortress.UI.Notifications;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    /// <summary>
    /// Small reusable button bridge for opening a screen through ScreenManager.
    /// Keeps scene buttons from activating panels directly.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class OpenScreenButtonUI : MonoBehaviour
    {
        [SerializeField] private string targetScreenId;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OpenTargetScreen);
        }

        private void Start()
        {
            // Bootstrap registers the service in Awake.
            if (targetScreenId == DeveloperToolsScreen.Id && DeveloperToolsService.Instance?.IsAvailable != true)
                gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenTargetScreen);
        }

        public void SetTargetScreen(string screenId)
        {
            targetScreenId = screenId;
        }

        private void OpenTargetScreen()
        {
            if (ScreenManager.Instance == null)
            {
                Debug.LogWarning("[OpenScreenButtonUI] ScreenManager is missing.");
                return;
            }

            if (targetScreenId == TerritoryLegacyTreeScreen.Id && !TerritoryLegacyTreeScreen.HasFirstPrestige)
            {
                NotificationQueue.Instance?.Enqueue(new NotificationRequest(
                    "legacy_tree_locked", "Mejoras bloqueadas",
                    TerritoryLegacyTreeScreen.UnlockMessage, NotificationCategory.Warning));
                return;
            }

            ScreenManager.Instance.OpenScreen(targetScreenId);
        }
    }
}
