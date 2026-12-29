using System;
using IdleHeroFortress.Fortress;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.DeveloperTools;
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
            [NonSerialized] public Image underline;
        }

        [Serializable]
        private sealed class BuildingShortcut
        {
            public BuildingDefinition building;
            public string label;
            public int position;
        }

        [SerializeField] private ScreenManager screenManager;
        [SerializeField] private Tab[] tabs;
        [SerializeField] private BuildingShortcut[] buildingShortcuts;
        [SerializeField] private Color inactiveBackground;
        [SerializeField] private Color inactiveText;
        [SerializeField] private Color activeBackground;

        private Tab[] shortcutTabs = Array.Empty<Tab>();
        private DungeonShortcut dungeon;
        private GameObject quantityButton;

        internal float ReservedHeight => ((RectTransform)transform).sizeDelta.y;

        internal bool HasShortcut(string screenId) =>
            buildingShortcuts != null && Array.Exists(buildingShortcuts,
                shortcut => shortcut?.building != null && shortcut.building.TargetScreenId == screenId);

        private void Awake()
        {
            if (tabs == null || tabs.Length == 0)
                return;

            Tab template = tabs[0];
            shortcutTabs = Array.ConvertAll(buildingShortcuts ?? Array.Empty<BuildingShortcut>(), shortcut =>
                CreateShortcut(shortcut, template));

            foreach (Tab tab in tabs)
                ConfigureTab(tab);
            foreach (Tab tab in shortcutTabs)
                ConfigureTab(tab);

            CreateQuantityButton(template);
            dungeon = new DungeonShortcut(transform.parent, template.label, template.background.sprite);
        }

        private void ConfigureTab(Tab tab)
        {
            if (tab?.background == null)
                return;

            var root = tab.background.gameObject;
            var layout = root.GetComponent<LayoutElement>() ?? root.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = 0;
            layout.flexibleWidth = 1;

            var label = tab.label;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = 34;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.offsetMin = new Vector2(0, 14);
            label.rectTransform.offsetMax = new Vector2(0, 64);

            var marker = new GameObject("ActiveUnderline", typeof(RectTransform), typeof(Image));
            marker.layer = gameObject.layer;
            marker.transform.SetParent(root.transform, false);
            tab.underline = marker.GetComponent<Image>();
            tab.underline.raycastTarget = false;
            tab.underline.color = activeBackground;
            RectTransform line = tab.underline.rectTransform;
            line.anchorMin = new Vector2(.12f, 0f);
            line.anchorMax = new Vector2(.88f, 0f);
            line.sizeDelta = new Vector2(0f, 8f);
            line.anchoredPosition = new Vector2(0f, 4f);
        }

        private void CreateQuantityButton(Tab template)
        {
            var root = quantityButton = new GameObject("UpgradeQuantity", typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-16, -188);
            rect.sizeDelta = new Vector2(174, 94);

            var background = root.GetComponent<Image>();
            background.sprite = template.background.sprite;
            background.type = template.background.type;
            background.color = inactiveBackground;
            TMP_Text label = Instantiate(template.label, root.transform);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(4, 0);
            label.rectTransform.offsetMax = new Vector2(-4, 0);
            label.color = activeBackground;
            label.enableAutoSizing = true;
            label.fontSizeMin = 28;
            label.fontSizeMax = 44;
            label.text = $"×{UpgradeBatch.Quantity}";
            root.GetComponent<Button>().onClick.AddListener(() =>
            {
                UpgradeBatch.Cycle();
                label.text = $"×{UpgradeBatch.Quantity}";
                screenManager?.CurrentScreen?.Refresh();
            });
        }

        private Tab CreateShortcut(BuildingShortcut shortcut, Tab template)
        {
            if (shortcut?.building == null)
                return null;

            string screenId = shortcut.building.TargetScreenId;
            var root = new GameObject(shortcut.label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            root.transform.SetSiblingIndex(shortcut.position);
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
            TMP_Text label = Instantiate(template.label, root.transform);
            label.text = shortcut.label;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            return new Tab { background = background, label = label, icon = icon, screenIds = new[] { screenId } };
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
            dungeon?.Close();
            bool showShortcuts = screen?.ScreenId != DeveloperToolsScreen.Id;
            dungeon?.SetVisible(showShortcuts);
            quantityButton?.SetActive(showShortcuts);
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
                Color foreground = active ? activeBackground : inactiveText;
                tab.underline.enabled = active;
                tab.background.color = Color.clear;
                if (tab.icon != null)
                    tab.icon.color = foreground;
                if (tab.label != null)
                {
                    tab.label.color = foreground;
                    tab.label.fontStyle = FontStyles.Bold;
                }
            }
        }
    }
}
