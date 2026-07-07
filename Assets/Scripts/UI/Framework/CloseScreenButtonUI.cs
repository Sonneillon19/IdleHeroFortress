using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    /// <summary>
    /// Reusable button bridge for closing the currently opened screen through ScreenManager.
    /// Temporary direct SetActive(false) buttons should be replaced with this component.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class CloseScreenButtonUI : MonoBehaviour
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(CloseCurrentScreen);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(CloseCurrentScreen);
        }

        private void CloseCurrentScreen()
        {
            if (ScreenManager.Instance == null)
            {
                Debug.LogWarning("[CloseScreenButtonUI] ScreenManager is missing.");
                return;
            }

            ScreenManager.Instance.CloseCurrentScreen();
        }
    }
}
