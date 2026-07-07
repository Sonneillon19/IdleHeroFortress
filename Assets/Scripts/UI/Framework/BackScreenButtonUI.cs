using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    /// <summary>
    /// Reusable button bridge for returning to the previous screen in ScreenManager history.
    /// If there is no history, it closes the current screen.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class BackScreenButtonUI : MonoBehaviour
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(BackOrClose);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(BackOrClose);
        }

        private void BackOrClose()
        {
            if (ScreenManager.Instance == null)
            {
                Debug.LogWarning("[BackScreenButtonUI] ScreenManager is missing.");
                return;
            }

            if (!ScreenManager.Instance.Back())
                ScreenManager.Instance.CloseCurrentScreen();
        }
    }
}
