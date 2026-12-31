using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    internal sealed class HeroCatalogPopup
    {
        private static readonly Color Ink = new Color32(21, 40, 55, 255);
        private static readonly Color Gold = new Color32(255, 199, 82, 255);
        private static readonly Color Panel = new Color32(53, 81, 102, 255);

        private readonly List<(HeroDefinition hero, Image portrait, TMP_Text label)> cards = new();
        private readonly GameObject overlay;
        private readonly TMP_Text buttonLabel;
        private readonly TMP_Text heading;
        private readonly TMP_Text hint;
        private readonly ScrollRect scroll;

        internal HeroCatalogPopup(HeroDatabase database, TMP_Text title, TMP_Text roster, Transform parent)
        {
            ProfileScreen.Place(title.rectTransform, title.transform.parent, 10, 4, 370, 60);
            ProfileScreen.Place(roster.rectTransform, roster.transform.parent, 382, 4, 340, 60);
            title.fontSizeMax = roster.fontSizeMax = 31;
            title.enableAutoSizing = roster.enableAutoSizing = true;
            title.fontSizeMin = roster.fontSizeMin = 20;
            var shortcut = ProfileScreen.Box(title.transform.parent, "HeroCatalogButton", 740, 4, 300, 60, Gold);
            shortcut.gameObject.AddComponent<Button>().onClick.AddListener(Open);
            buttonLabel = ProfileScreen.MakeLabel(title, shortcut.transform, "", 4, 0, 292, 60, 28);
            buttonLabel.color = Ink;

            var shade = ProfileScreen.Box(parent, "HeroCatalog", 0, 0, 0, 0, new Color32(6, 17, 27, 214));
            overlay = shade.gameObject;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Button>().onClick.AddListener(Close);

            var window = ProfileScreen.Box(shade.transform, "Collection", 0, 0, 1000, 944, Ink);
            window.rectTransform.anchorMin = window.rectTransform.anchorMax = window.rectTransform.pivot = new Vector2(.5f, .5f);
            window.rectTransform.anchoredPosition = Vector2.zero;
            heading = ProfileScreen.MakeLabel(title, window.transform, "", 24, 8, 714, 72, 36);
            heading.color = Gold;
            var close = ProfileScreen.Box(window.transform, "Close", 756, 10, 220, 66, Panel);
            close.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            ProfileScreen.MakeLabel(title, close.transform, "Cerrar", 0, 0, 220, 66, 29);

            var viewport = ProfileScreen.Box(window.transform, "Viewport", 20, 86, 960, 790, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 50;
            var grid = new GameObject("Cards", typeof(RectTransform), typeof(GridLayoutGroup));
            grid.layer = parent.gameObject.layer;
            var content = (RectTransform)grid.transform;
            content.SetParent(viewport.transform, false);
            content.anchorMin = Vector2.up;
            content.anchorMax = Vector2.one;
            content.pivot = Vector2.up;
            content.anchoredPosition = Vector2.zero;
            var layout = grid.GetComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.cellSize = new Vector2(312, 187);
            layout.spacing = new Vector2(12, 12);
            scroll.content = content;
            foreach (var hero in database.Heroes)
            {
                if (hero == null || !hero.IsCollectible) continue;
                var card = ProfileScreen.Box(content, "Hero", 0, 0, 312, 187, Panel);
                var portrait = ProfileScreen.Box(card.transform, "Portrait", 88, 6, 136, 136, Color.white);
                portrait.sprite = hero.Portrait != null ? hero.Portrait : hero.CombatSprite;
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                var label = ProfileScreen.MakeLabel(title, card.transform, "", 8, 143, 296, 40, 27);
                cards.Add((hero, portrait, label));
            }
            int rows = (cards.Count + 2) / 3;
            content.sizeDelta = new Vector2(0, rows * (layout.cellSize.y + layout.spacing.y) - layout.spacing.y);
            hint = ProfileScreen.MakeLabel(title, window.transform, "", 16, 882, 968, 52, 28);
            Close();
        }

        internal void Refresh(SaveData save)
        {
            int acquired = 0;
            foreach (var card in cards)
            {
                bool owned = save?.UnlockedHeroes.Contains(card.hero.HeroId) == true;
                if (owned) acquired++;
                if (!overlay.activeSelf) continue;
                card.portrait.enabled = card.portrait.sprite != null;
                card.portrait.color = owned ? Color.white : new Color32(7, 19, 30, 255);
                card.label.text = owned ? card.hero.HeroName : card.hero.IsStoryRecruit
                    ? $"Desierto · Oleada {card.hero.RecruitAfterWave}"
                    : card.hero.HeroId == "bastion"
                    ? "??? · Oleada 25"
                    : ForestStory.IsCompanion(card.hero.HeroId)
                        ? "??? · Rescate del bosque"
                        : "???  ·  " + RarityPalette.HeroLabel(card.hero.Rarity);
            }
            buttonLabel.text = $"Colección {acquired}/{cards.Count}";
            heading.text = $"Colección de héroes   {acquired}/{cards.Count}";
            hint.text = acquired == cards.Count ? "¡Colección completa!" : "Completa la historia de cada territorio y abre cofres en la Tienda.";
        }

        private void Open()
        {
            overlay.SetActive(true);
            Refresh(SaveManager.Instance?.CurrentSave);
            scroll.verticalNormalizedPosition = 1f;
        }

        internal void Close() => overlay.SetActive(false);
    }
}
