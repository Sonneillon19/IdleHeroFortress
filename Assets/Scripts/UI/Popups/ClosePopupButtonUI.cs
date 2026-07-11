using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Popups
{
    [RequireComponent(typeof(Button))]
    public sealed class ClosePopupButtonUI : MonoBehaviour
    {
        [SerializeField] private UIPopup targetPopup;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(ClosePopup);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(ClosePopup);
        }

        private void ClosePopup()
        {
            if (targetPopup != null)
                targetPopup.Close();
            else
                PopupManager.Instance?.CloseCurrent();
        }
    }
}
