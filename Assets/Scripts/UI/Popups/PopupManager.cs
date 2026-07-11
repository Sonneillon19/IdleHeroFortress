using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.UI.Popups
{
    public sealed class PopupManager : MonoBehaviour
    {
        public static PopupManager Instance { get; private set; }

        [SerializeField] private List<UIPopup> registeredPopups = new();

        private readonly Dictionary<string, UIPopup> popupsById = new();
        private readonly Queue<string> pendingPopupIds = new();

        public UIPopup CurrentPopup { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RegisterConfiguredPopups();
        }

        public void RegisterPopup(UIPopup popup)
        {
            if (popup == null || string.IsNullOrWhiteSpace(popup.PopupId))
                return;

            if (popupsById.ContainsKey(popup.PopupId))
            {
                Debug.LogWarning($"[PopupManager] Duplicate PopupId ignored: {popup.PopupId}", popup);
                return;
            }

            popup.Initialize();
            popupsById.Add(popup.PopupId, popup);
        }

        public bool RequestOpen(string popupId)
        {
            if (!popupsById.ContainsKey(popupId))
            {
                Debug.LogWarning($"[PopupManager] Popup not registered: {popupId}", this);
                return false;
            }

            if (CurrentPopup == null)
                return OpenNow(popupId);

            if (CurrentPopup.PopupId == popupId || pendingPopupIds.Contains(popupId))
                return false;

            pendingPopupIds.Enqueue(popupId);
            return true;
        }

        public void CloseCurrent()
        {
            CurrentPopup?.Close();
        }

        internal void NotifyPopupClosed(UIPopup popup)
        {
            if (CurrentPopup != popup)
                return;

            CurrentPopup = null;

            if (pendingPopupIds.Count > 0)
                OpenNow(pendingPopupIds.Dequeue());
        }

        private bool OpenNow(string popupId)
        {
            if (!popupsById.TryGetValue(popupId, out UIPopup popup) || popup == null)
                return false;

            CurrentPopup = popup;
            CurrentPopup.Open();
            return true;
        }

        private void RegisterConfiguredPopups()
        {
            popupsById.Clear();

            foreach (UIPopup popup in registeredPopups)
                RegisterPopup(popup);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
