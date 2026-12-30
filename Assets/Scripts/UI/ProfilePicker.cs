using System;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    internal sealed class ProfilePicker
    {
        internal enum Category { Appearance, Outfit, Frame }

        private static readonly Color Ink = new Color32(21, 40, 55, 255);
        private static readonly Color Panel = new Color32(53, 81, 102, 255);
        private static readonly Color Gold = new Color32(255, 199, 82, 255);
        private static readonly string[] Appearances = { "Castaño", "Cabello oscuro" };

        private readonly Texture2D baseAtlas;
        private readonly Texture2D outfits;
        private readonly Texture2D frames;
        private readonly Action refresh;
        private readonly GameObject overlay;
        private readonly RectTransform window;
        private readonly TMP_Text title;
        private readonly TMP_Text feedback;
        private readonly TMP_Text[] captions = new TMP_Text[WaveRewards.FrameNames.Length];
        private readonly RawImage[] previews = new RawImage[WaveRewards.FrameNames.Length];
        private readonly RawImage[] borders = new RawImage[WaveRewards.FrameNames.Length];
        private readonly Button[] options = new Button[WaveRewards.FrameNames.Length];
        private Category category;
        private int selected;

        internal ProfilePicker(Transform parent, TMP_Text template, Texture2D atlas,
            Texture2D outfitAtlas, Texture2D frameAtlas, Action refreshProfile)
        {
            baseAtlas = atlas;
            outfits = outfitAtlas;
            frames = frameAtlas;
            refresh = refreshProfile;
            var shade = ProfileScreen.Box(parent, "ProfilePicker", 0, 0, 0, 0, new Color32(6, 17, 27, 210));
            overlay = shade.gameObject;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Button>().onClick.AddListener(Close);

            var panel = ProfileScreen.Box(shade.transform, "Options", 0, 0, 928, 800, Ink);
            window = panel.rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(.5f, .5f);
            window.anchoredPosition = Vector2.zero;
            title = ProfileScreen.MakeLabel(template, window, "", 16, 8, 896, 68, 42);
            title.color = Gold;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var card = ProfileScreen.Box(window, "Option", 20 + i % 2 * 452, 82 + i / 2 * 190, 436, 174, Panel);
                options[i] = card.gameObject.AddComponent<Button>();
                options[i].targetGraphic = card;
                options[i].onClick.AddListener(() => Select(index));
                previews[i] = Preview(card.transform, 14, 16, 142);
                borders[i] = Preview(card.transform, 0, 2, 170);
                borders[i].texture = frames;
                captions[i] = ProfileScreen.MakeLabel(template, card.transform, "", 172, 8, 254, 158, 32);
            }

            feedback = ProfileScreen.MakeLabel(template, window, "", 20, 0, 888, 52, 27);
            feedback.color = Gold;
            var cancel = ActionButton(template, "Cancelar", 20, Panel, Close);
            var apply = ActionButton(template, "Aplicar", 472, Gold, Apply);
            apply.GetComponentInChildren<TMP_Text>().color = Ink;
            foreach (var rect in new[] { feedback.rectTransform, cancel, apply })
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0, 0);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, rect == feedback.rectTransform ? 142 : 84);
            }
            Close();
        }

        private RectTransform ActionButton(TMP_Text template, string caption, int x, Color color,
            UnityEngine.Events.UnityAction action)
        {
            var box = ProfileScreen.Box(window, caption, x, 0, 436, 70, color);
            box.gameObject.AddComponent<Button>().onClick.AddListener(action);
            ProfileScreen.MakeLabel(template, box.transform, caption, 0, 0, 436, 70, 34);
            return box.rectTransform;
        }

        private static RawImage Preview(Transform parent, int x, int y, int size)
        {
            var image = new GameObject("Preview", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            ProfileScreen.Place(image.rectTransform, parent, x, y, size, size);
            image.raycastTarget = false;
            return image;
        }

        internal void Open(Category kind)
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null) return;
            category = kind;
            var profile = save.Profile;
            var labels = kind == Category.Appearance ? Appearances :
                kind == Category.Frame ? WaveRewards.FrameNames : WaveRewards.OutfitNames;
            title.text = kind == Category.Appearance ? "Elige tu aspecto" :
                kind == Category.Frame ? "Elige un marco" : "Elige un traje";
            int visible = 0;
            int current = kind == Category.Appearance ? profile.Appearance :
                kind == Category.Frame ? profile.Frame : profile.Outfit;
            for (int i = 0; i < options.Length; i++)
            {
                bool available = i < labels.Length && (kind == Category.Appearance ||
                    WaveRewards.OwnsCosmetic(save, i, kind == Category.Frame));
                options[i].gameObject.SetActive(available);
                if (!available) continue;
                ((RectTransform)options[i].transform).anchoredPosition =
                    new Vector2(20 + visible % 2 * 452, -82 - visible / 2 * 190);
                visible++;
                captions[i].text = labels[i];
                int appearance = kind == Category.Appearance ? i : profile.Appearance;
                int outfit = kind == Category.Outfit ? i : profile.Outfit;
                float x = outfit % 2 * .5f;
                float y = appearance == 0 ? .5f : 0;
                previews[i].texture = outfit < 2 ? baseAtlas : outfits;
                previews[i].uvRect = kind == Category.Frame
                    ? new Rect(x + .105f, y + .21f, .29f, .29f) : new Rect(x, y, .5f, .5f);
                borders[i].enabled = kind == Category.Frame && i > 0;
                if (borders[i].enabled) borders[i].uvRect = WaveRewardsScreen.FrameRect(i);
            }
            window.sizeDelta = new Vector2(928, 230 + ((visible + 1) / 2) * 190);
            overlay.SetActive(true);
            Select(current);
        }

        private void Select(int index)
        {
            selected = index;
            for (int i = 0; i < options.Length; i++)
            {
                if (!options[i].gameObject.activeSelf) continue;
                options[i].image.color = i == index ? Gold : Panel;
                captions[i].color = i == index ? Ink : Color.white;
            }
            feedback.text = "Selección · " + captions[index].text;
        }

        private void Apply()
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save == null) return;
            var snapshot = save.CreateSnapshot();
            SetChoice(snapshot.Profile);
            if (!manager.TrySaveSnapshot(snapshot))
            {
                feedback.text = "No se pudo guardar. Vuelve a intentarlo.";
                return;
            }
            SetChoice(save.Profile);
            refresh();
            Close();
        }

        private void SetChoice(PlayerProfileData profile)
        {
            if (category == Category.Appearance) profile.Appearance = selected;
            else if (category == Category.Outfit) profile.Outfit = selected;
            else profile.Frame = selected;
        }

        internal void Close() => overlay.SetActive(false);
    }
}
