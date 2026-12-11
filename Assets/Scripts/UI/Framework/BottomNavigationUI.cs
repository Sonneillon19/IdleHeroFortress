using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    public sealed class BottomNavigationUI : MonoBehaviour
    {
        [Serializable]
        private sealed class Tab
        {
            public Image background;
            public Image icon;
            public TMP_Text label;
            public string[] screenIds;
        }

        [SerializeField] private ScreenManager screenManager;
        [SerializeField] private Tab[] tabs;
        [SerializeField] private Color inactiveBackground;
        [SerializeField] private Color inactiveText;
        [SerializeField] private Color activeBackground;
        [SerializeField] private Color activeText;

        private void OnEnable()
        {
            if (screenManager == null)
                return;

            screenManager.CurrentScreenChanged += Refresh;
            Refresh(screenManager.CurrentScreen);
        }

        private void OnDisable()
        {
            if (screenManager != null)
                screenManager.CurrentScreenChanged -= Refresh;
        }

        private void Refresh(UIScreen screen)
        {
            if (tabs == null)
                return;

            // Overlays such as offline rewards keep the underlying tab highlighted.
            Tab selected = screen == null ? null : Array.Find(tabs, tab =>
                tab?.screenIds != null && Array.IndexOf(tab.screenIds, screen.ScreenId) >= 0);
            if (screen != null && selected == null)
                return;

            foreach (Tab tab in tabs)
            {
                if (tab == null)
                    continue;

                bool active = tab == selected;
                Color foreground = active ? activeText : inactiveText;
                if (tab.background != null)
                    tab.background.color = active ? activeBackground : inactiveBackground;
                if (tab.icon != null)
                    tab.icon.color = foreground;
                if (tab.label != null)
                {
                    tab.label.color = foreground;
                    tab.label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }
    }
}
