using System;
using IdleHeroFortress.Fortress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    public sealed class BottomNavigationUI : MonoBehaviour
    {
        private const float ShortcutRowHeight = 92f;

        [Serializable]
        private sealed class Tab
        {
            public Image background;
            public Image icon;
            public TMP_Text label;
            public string[] screenIds;
        }

        [Serializable]
        private sealed class BuildingShortcut
        {
            public BuildingDefinition building;
            public string label;
        }

        [SerializeField] private ScreenManager screenManager;
        [SerializeField] private Tab[] tabs;
        [SerializeField] private BuildingShortcut[] buildingShortcuts;
        [SerializeField] private Color inactiveBackground;
        [SerializeField] private Color inactiveText;
        [SerializeField] private Color activeBackground;
        [SerializeField] private Color activeText;

        private Tab[] shortcutTabs = Array.Empty<Tab>();

        internal float ReservedHeight => ((RectTransform)transform).sizeDelta.y +
            (buildingShortcuts?.Length > 0 ? ShortcutRowHeight : 0f);

        internal bool HasShortcut(string screenId) =>
            buildingShortcuts != null && Array.Exists(buildingShortcuts,
                shortcut => shortcut?.building != null && shortcut.building.TargetScreenId == screenId);

        private void Awake()
        {
            if (buildingShortcuts == null || buildingShortcuts.Length == 0 || tabs == null || tabs.Length == 0)
                return;

            Tab template = tabs[0];
            var row = new GameObject("BuildingShortcuts", typeof(RectTransform), typeof(Image),
                typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            row.layer = gameObject.layer;
            var rect = (RectTransform)row.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, ShortcutRowHeight);
            row.GetComponent<LayoutElement>().ignoreLayout = true;
            row.GetComponent<Image>().color = GetComponent<Image>().color;

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 8, 8);
            layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            shortcutTabs = Array.ConvertAll(buildingShortcuts, shortcut => CreateShortcut(shortcut, template, rect));
        }

        private Tab CreateShortcut(BuildingShortcut shortcut, Tab template, Transform parent)
        {
            if (shortcut?.building == null)
                return null;

            string screenId = shortcut.building.TargetScreenId;
            var root = new GameObject(shortcut.label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = gameObject.layer;
            root.transform.SetParent(parent, false);
            Image background = root.GetComponent<Image>();
            background.sprite = template.background.sprite;
            background.type = template.background.type;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => screenManager?.OpenScreen(screenId, false));

            Image icon = Instantiate(template.icon, root.transform);
            icon.sprite = shortcut.building.Icon;
            icon.color = Color.white;
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(22f, 0f);
            iconRect.sizeDelta = new Vector2(48f, 48f);

            TMP_Text label = Instantiate(template.label, root.transform);
            label.text = shortcut.label;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 34;
            label.fontSizeMax = 34;
            label.raycastTarget = false;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(68f, 0f);
            labelRect.offsetMax = new Vector2(-18f, 0f);

            // Keep the colored building artwork while tinting the text and frame.
            return new Tab { background = background, label = label, screenIds = new[] { screenId } };
        }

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
            Tab selected = screen == null ? null : FindTab(shortcutTabs, screen.ScreenId) ?? FindTab(tabs, screen.ScreenId);
            if (screen != null && selected == null)
                return;

            ApplyStyle(tabs, selected);
            ApplyStyle(shortcutTabs, selected);
        }

        private static Tab FindTab(Tab[] candidates, string screenId) => Array.Find(candidates, tab =>
            tab?.screenIds != null && Array.IndexOf(tab.screenIds, screenId) >= 0);

        private void ApplyStyle(Tab[] candidates, Tab selected)
        {
            foreach (Tab tab in candidates)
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
