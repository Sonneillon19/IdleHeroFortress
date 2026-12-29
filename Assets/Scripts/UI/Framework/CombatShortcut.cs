using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    internal abstract class CombatShortcut
    {
        private readonly TMP_Text template;
        private readonly Sprite frame;
        private readonly Button toggle;
        private readonly RectTransform panel;
        protected readonly TMP_Text info;
        protected readonly Button action;

        protected CombatShortcut(Transform parent, TMP_Text template, Sprite frame, string title, int y, string caption)
        {
            this.template = template;
            this.frame = frame;
            toggle = CreateButton(parent, title, 16, y, 214, Toggle);
            toggle.image.color = new Color32(23, 42, 59, 255);
            panel = CreateRect(parent, title + "Panel", 16, 204, 480, 444);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color32(23, 42, 59, 255);
            background.sprite = frame;
            background.type = Image.Type.Sliced;
            CreateButton(panel, "Cerrar", 14, 348, 452, Close);
            info = CreateText(panel, "Info");
            info.rectTransform.anchorMin = new Vector2(0, .4f);
            info.rectTransform.anchorMax = Vector2.one;
            info.rectTransform.offsetMin = new Vector2(24, 0);
            info.rectTransform.offsetMax = new Vector2(-24, -12);
            info.textWrappingMode = TextWrappingModes.Normal;
            info.fontSizeMax = 33;
            info.fontSizeMin = 23;
            action = CreateButton(panel, caption, 14, 264, 452, PerformAction);
            action.image.color = new Color32(255, 196, 71, 255);
            action.GetComponentInChildren<TMP_Text>().color = new Color32(20, 36, 54, 255);
            Close();
        }

        internal void Close() => panel.gameObject.SetActive(false);
        internal void SetVisible(bool visible) => toggle.gameObject.SetActive(visible);

        private void Toggle()
        {
            if (panel.gameObject.activeSelf)
            {
                Close();
                return;
            }
            panel.SetAsLastSibling();
            panel.gameObject.SetActive(true);
            OnOpen();
        }

        protected abstract void OnOpen();
        protected abstract void PerformAction();

        private Button CreateButton(Transform parent, string caption, int x, int y, int width, Action action)
        {
            var rect = CreateRect(parent, caption, x, y, width, 76);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = frame;
            image.type = Image.Type.Sliced;
            image.color = new Color32(56, 89, 112, 255);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(rect, "Label").text = caption;
            button.onClick.AddListener(() => action());
            return button;
        }

        private TMP_Text CreateText(Transform parent, string name)
        {
            var label = UnityEngine.Object.Instantiate(template, parent);
            label.name = name;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = 34;
            label.color = new Color32(255, 241, 214, 255);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform CreateRect(Transform parent, string name, int x, int y, int width, int height)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = parent.gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
