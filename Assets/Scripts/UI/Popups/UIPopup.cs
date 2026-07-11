using UnityEngine;

namespace IdleHeroFortress.UI.Popups
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPopup : MonoBehaviour
    {
        [SerializeField] private string popupId;
        [SerializeField] private GameObject root;

        private CanvasGroup canvasGroup;
        private bool initialized;

        public string PopupId => popupId;
        public bool IsOpen { get; private set; }

        protected virtual void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();

            if (root == null)
                root = gameObject;

            Initialize();
            SetVisible(false);
        }

        public void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            OnInitialize();
        }

        public void Open()
        {
            Initialize();
            IsOpen = true;
            SetVisible(true);
            OnOpen();
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            OnClose();
            IsOpen = false;
            SetVisible(false);
            PopupManager.Instance?.NotifyPopupClosed(this);
        }

        protected virtual void OnInitialize() { }
        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }

        private void SetVisible(bool visible)
        {
            if (root != null)
                root.SetActive(visible);

            if (canvasGroup == null)
                return;

            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
    }
}
