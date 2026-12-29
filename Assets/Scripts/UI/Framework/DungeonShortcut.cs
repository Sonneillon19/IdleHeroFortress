using System;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Offline;
using IdleHeroFortress.Progression.Territories;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    internal sealed class DungeonShortcut
    {
        private const int DustReward = 30;
        private readonly TMP_Text template;
        private readonly Sprite frame;
        private readonly RectTransform panel;
        private readonly TMP_Text dungeonInfo;
        private readonly Button challenge;
        private readonly Button toggle;

        internal DungeonShortcut(Transform parent, TMP_Text template, Sprite frame)
        {
            this.template = template;
            this.frame = frame;
            toggle = CreateButton(parent, "Mazmorra", 16, 116, 214, OpenDungeon);
            panel = CreateRect(parent, "DungeonPanel", 16, 204, 480, 444);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color32(23, 42, 59, 255);
            background.sprite = frame;
            background.type = Image.Type.Sliced;
            CreateButton(panel, "Cerrar", 14, 348, 452, Close);
            dungeonInfo = CreateText(panel, "DungeonInfo");
            dungeonInfo.rectTransform.anchorMin = new Vector2(0, .4f);
            dungeonInfo.rectTransform.anchorMax = Vector2.one;
            dungeonInfo.rectTransform.offsetMin = new Vector2(24, 0);
            dungeonInfo.rectTransform.offsetMax = new Vector2(-24, -12);
            dungeonInfo.textWrappingMode = TextWrappingModes.Normal;
            dungeonInfo.fontSizeMax = 33;
            dungeonInfo.fontSizeMin = 23;
            challenge = CreateButton(panel, "Combatir", 14, 264, 452, Fight);
            challenge.image.color = new Color32(255, 196, 71, 255);
            challenge.GetComponentInChildren<TMP_Text>().color = new Color32(20, 36, 54, 255);
            toggle.image.color = new Color32(23, 42, 59, 255);
            Close();
        }

        internal void Close() => panel.gameObject.SetActive(false);

        internal void SetVisible(bool visible) => toggle.gameObject.SetActive(visible);

        private void OpenDungeon()
        {
            if (panel.gameObject.activeSelf) { Close(); return; }
            panel.gameObject.SetActive(true);
            var save = SaveManager.Instance?.CurrentSave;
            long remaining = (save?.DungeonReadyAtUtcTicks ?? 0) - DateTime.UtcNow.Ticks;
            challenge.interactable = save != null && remaining <= 0;
            dungeonInfo.text = remaining > 0
                ? $"Mazmorra\nDisponible en {TimeSpan.FromTicks(remaining):hh\\:mm\\:ss}"
                : $"Mazmorra del bosque\nDuelo simulado contra el último jefe alcanzado.\n+{DustReward} polvo de forja · 24 h tras vencer";
        }

        private void Fight()
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save == null || save.DungeonReadyAtUtcTicks > DateTime.UtcNow.Ticks) return;
            var territory = TerritoryManager.Instance;
            bool won = OfflineExpeditionSimulator.TryDungeon(save, territory?.ActiveTerritory, territory?.ActiveProgress,
                UnityEngine.Object.FindAnyObjectByType<HeroSpawner>(), UnityEngine.Object.FindAnyObjectByType<EnemySpawner>(), out string result);
            dungeonInfo.text = result;
            if (!won) return;
            int previous = save.GetResourceAmount(ResourceType.ForgeDust);
            int updated = (int)Math.Min(int.MaxValue, (long)previous + DustReward);
            long oldTime = save.DungeonReadyAtUtcTicks;
            save.SetResourceAmount(ResourceType.ForgeDust, updated);
            save.DungeonReadyAtUtcTicks = DateTime.UtcNow.AddHours(24).Ticks;
            if (!manager.TrySave())
            {
                save.SetResourceAmount(ResourceType.ForgeDust, previous);
                save.DungeonReadyAtUtcTicks = oldTime;
                dungeonInfo.text = "No se pudo guardar. Inténtalo de nuevo.";
                return;
            }
            ResourceSystem.Instance?.PublishResourceChanged(ResourceType.ForgeDust, previous, updated);
            challenge.interactable = false;
            dungeonInfo.text += $"\n+{updated - previous} polvo de forja";
        }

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
