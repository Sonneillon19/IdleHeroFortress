using System;
using System.Collections;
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
            [NonSerialized] public Button button;
        }

        [Serializable]
        private sealed class BuildingShortcut
        {
            public BuildingDefinition building;
            public string label;
            public int position;
        }

        [SerializeField] private ScreenManager screenManager;
        [SerializeField] private ShopScreen shop;
        [SerializeField] private Button missionsButton;
        [SerializeField] private Image missionsIcon;
        [SerializeField] private TMP_Text missionsLabel;
        [SerializeField] private Tab[] tabs;
        [SerializeField] private BuildingShortcut[] buildingShortcuts;
        [SerializeField] private Color inactiveBackground;
        [SerializeField] private Color inactiveText;
        [SerializeField] private Color activeBackground;

        private Tab[] shortcutTabs = Array.Empty<Tab>();
        private DungeonShortcut dungeon;
        private Tab shopTab;
        private GameObject quantityButton;
        internal RectTransform QuantityButton => quantityButton?.transform as RectTransform;
        private RectTransform animatedIcon;
        private Coroutine iconRoutine;

        internal float ReservedHeight => ((RectTransform)transform).sizeDelta.y;

        internal RectTransform GuideTarget(string screenId)
        {
            if (screenId == "MissionsScreen") return missionsButton?.transform as RectTransform;
            var tab = screenId == shop?.ScreenId ? shopTab : FindTab(shortcutTabs, screenId) ?? FindTab(tabs, screenId);
            return tab?.background.rectTransform;
        }

        internal bool HasShortcut(string screenId) =>
            buildingShortcuts != null && Array.Exists(buildingShortcuts,
                shortcut => shortcut?.building != null && shortcut.building.TargetScreenId == screenId);

        private void Awake()
        {
            if (tabs == null || tabs.Length == 0)
                return;

            Tab template = tabs[0];
            shortcutTabs = Array.ConvertAll(buildingShortcuts ?? Array.Empty<BuildingShortcut>(), shortcut =>
                shortcut?.building == null ? null : CreateShortcut(shortcut.label, shortcut.building.TargetScreenId,
                    shortcut.building.Icon, shortcut.position, template));

            if (shop != null)
            {
                shopTab = CreateShortcut("Tienda", shop.ScreenId, shop.ChestIcon, 5, template);
                ConfigureTab(shopTab);
            }
            PlaceMissionsButton();

            foreach (Tab tab in tabs)
                ConfigureTab(tab);
            foreach (Tab tab in shortcutTabs)
                ConfigureTab(tab);

            CreateQuantityButton(template);
            dungeon = new DungeonShortcut(transform.parent, template.label, template.background.sprite);
        }

        private void PlaceMissionsButton()
        {
            if (missionsButton == null) return;
            var rect = (RectTransform)missionsButton.transform;
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(16, -204);
            rect.sizeDelta = new Vector2(104, 104);
            missionsLabel.gameObject.SetActive(false);
            missionsIcon.rectTransform.anchorMin = missionsIcon.rectTransform.anchorMax = new Vector2(.5f, .5f);
            missionsIcon.rectTransform.anchoredPosition = Vector2.zero;
            missionsIcon.rectTransform.sizeDelta = new Vector2(64, 64);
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

        private Tab CreateShortcut(string labelText, string screenId, Sprite sprite, int position, Tab template)
        {
            var root = new GameObject(labelText, typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            root.transform.SetSiblingIndex(position);
            Image background = root.GetComponent<Image>();
            background.sprite = template.background.sprite;
            background.type = template.background.type;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => screenManager?.OpenScreen(screenId, false));

            Image icon = Instantiate(template.icon, root.transform);
            icon.sprite = sprite;
            icon.color = Color.white;
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            TMP_Text label = Instantiate(template.label, root.transform);
            label.text = labelText;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            return new Tab { background = background, label = label, icon = icon, button = button, screenIds = new[] { screenId } };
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
            ResetIcon();
            if (screenManager != null)
                screenManager.CurrentScreenChanged -= Refresh;
        }

        private void Update()
        {
            if (shopTab == null) return;
            bool unlocked = ForestStory.ShopUnlocked(Managers.SaveManager.Instance?.CurrentSave);
            var button = shopTab.button;
            if (button.interactable == unlocked) return;
            button.interactable = unlocked;
            shopTab.label.text = unlocked ? "Tienda" : "Tienda 25";
        }

        private void Refresh(UIScreen screen)
        {
            dungeon?.Close();
            bool showShortcuts = screen?.ScreenId != DeveloperToolsScreen.Id && screen?.ScreenId != "offline_progress";
            dungeon?.SetVisible(showShortcuts);
            if (missionsButton != null)
            {
                missionsButton.gameObject.SetActive(showShortcuts);
                missionsButton.image.color = inactiveBackground;
                missionsIcon.color = screen?.ScreenId == "MissionsScreen" ? activeBackground : inactiveText;
            }
            quantityButton?.SetActive(showShortcuts);
            if (tabs == null)
                return;

            // Overlays such as offline rewards keep the underlying tab highlighted.
            Tab selected = screen == null ? null : FindTab(shortcutTabs, screen.ScreenId) ?? FindTab(tabs, screen.ScreenId);
            if (screen == shop) selected = shopTab;
            if (screen != null && selected == null && screen.ScreenId != "MissionsScreen")
                return;

            if (shopTab != null) ApplyStyle(shopTab, shopTab == selected);
            ApplyStyle(tabs, selected);
            ApplyStyle(shortcutTabs, selected);

            var icon = screen?.ScreenId == "MissionsScreen" ? missionsIcon : selected?.icon;
            if (animatedIcon == icon?.rectTransform) return;
            ResetIcon();
            if (icon != null && isActiveAndEnabled)
            {
                animatedIcon = icon.rectTransform;
                iconRoutine = StartCoroutine(PulseIcon());
            }
        }

        private IEnumerator PulseIcon()
        {
            float elapsed = 0;
            while (elapsed < .22f)
            {
                float pulse = Mathf.Sin(Mathf.PI * elapsed / .22f);
                animatedIcon.localScale = Vector3.one * (1 + .14f * pulse);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            animatedIcon.localScale = Vector3.one;
            iconRoutine = null;
        }

        private void ResetIcon()
        {
            if (iconRoutine != null) StopCoroutine(iconRoutine);
            iconRoutine = null;
            if (animatedIcon != null) animatedIcon.localScale = Vector3.one;
            animatedIcon = null;
        }

        private static Tab FindTab(Tab[] candidates, string screenId) => Array.Find(candidates, tab =>
            tab?.screenIds != null && Array.IndexOf(tab.screenIds, screenId) >= 0);

        private void ApplyStyle(Tab[] candidates, Tab selected)
        {
            foreach (Tab tab in candidates)
            {
                if (tab != null) ApplyStyle(tab, tab == selected);
            }
        }

        private void ApplyStyle(Tab tab, bool active)
        {
            Color foreground = active ? activeBackground : inactiveText;
            tab.underline.enabled = active;
            tab.background.color = Color.clear;
            if (tab.icon != null) tab.icon.color = foreground;
            if (tab.label != null)
            {
                tab.label.color = foreground;
                tab.label.fontStyle = FontStyles.Bold;
            }
        }
    }
}
