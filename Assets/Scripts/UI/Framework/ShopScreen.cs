using System.Collections;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    public sealed class ShopScreen : UIScreen
    {
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private TMP_Text template;
        [SerializeField] private Sprite frame;
        [SerializeField] private Sprite chestIcon;
        internal Sprite ChestIcon => chestIcon;

        private static readonly Color Navy = new Color32(23, 42, 59, 255);
        private static readonly Color Slate = new Color32(53, 81, 101, 255);
        private static readonly Color Cream = new Color32(255, 241, 216, 255);
        private static readonly Color Gold = new Color32(255, 196, 71, 255);
        private static readonly Color Cyan = new Color32(106, 221, 255, 255);

        private TMP_Text balance;
        private TMP_Text notice;
        private readonly Button[] singles = new Button[2];
        private readonly Button[] batches = new Button[2];
        private RectTransform overlay;
        private RectTransform panel;
        private TMP_Text heading;
        private TMP_Text summary;
        private RewardAnimation opening;
        internal bool ShowingRewards => opening.IsPlaying || overlay.gameObject.activeSelf;
        private readonly Card[] cards = new Card[ChestService.BatchSize];

        private sealed class Card
        {
            internal CanvasGroup group;
            internal Image border;
            internal Image icon;
            internal TMP_Text name;
            internal TMP_Text detail;
        }

        protected override void OnInitialize()
        {
            var background = gameObject.AddComponent<Image>();
            background.color = Navy;
            Label(transform, "Tienda", 20, 12, 470, 85, 54, Cream);
            balance = Label(transform, "", 500, 12, 550, 85, 40, Cyan);
            BuildChest(ChestType.Heroes, 110, "Cofre de héroes",
                $"Repetido: +1 pieza · {HeroDefinition.PiecesPerEvolution} piezas suben la rareza\nPrismático repetido: +{HeroDefinition.MaxRarityCompensation} gemas", Gold);
            BuildChest(ChestType.Equipment, 388, "Cofre de equipo",
                "Armas y armaduras para tus héroes.\nMejora y fusiona las piezas en Forja.", Cyan);
            notice = Label(transform, "", 48, 656, 984, 44, 30, Cream);

            Label(transform, "Más ofertas", 24, 698, 1032, 84, 38, Cream);
            string[] offers = { "Paquetes de gemas", "Bolsas de oro", "Polvo de forja" };
            for (int i = 0; i < offers.Length; i++)
            {
                float x = 24 + i * 348;
                Frame(transform, x, 796, 336, 220, Slate);
                Label(transform, offers[i], x + 12, 810, 312, 104, 34, Cream);
                Label(transform, "Próximamente", x + 12, 918, 312, 76, 26, Cyan);
            }
            BuildResults();
            opening = new RewardAnimation(this, template);
            opening.PrepareChest(chestIcon);
        }

        protected override void OnOpen()
        {
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
        }

        protected override void OnClose()
        {
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            opening.Cancel();
            DismissResults();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            opening?.Destroy();
            if (overlay != null) Destroy(overlay.gameObject);
        }

        private void OnResourceChanged(ResourceChangedEvent change)
        {
            if (change.ResourceType == ResourceType.Gems) Refresh();
        }

        protected override void OnRefresh()
        {
            int gems = SaveManager.Instance?.CurrentSave?.Gems ?? 0;
            balance.text = $"{ResourceAmountFormatter.FormatAmount(gems)} gemas";
            bool canOpenBatch = gems >= ChestService.Price * ChestService.BatchSize;
            foreach (var button in singles) button.interactable = gems >= ChestService.Price;
            foreach (var button in batches) button.interactable = canOpenBatch;
            notice.text = canOpenBatch ? "" : "Consigue más gemas en Misiones.";
        }

        private void BuildChest(ChestType type, float y, string title, string description, Color accent)
        {
            Frame(transform, 24, y, 1032, 266, Slate);
            Icon(transform, chestIcon, 48, y + 18, 144, 144);
            Label(transform, title, 206, y + 8, 820, 68, 44, accent);
            Label(transform, description, 206, y + 76, 820, 82, 29, Cream);
            singles[(int)type] = Purchase(type, 52, y + 164, 1, accent);
            batches[(int)type] = Purchase(type, 554, y + 164, ChestService.BatchSize, accent);
        }

        private Button Purchase(ChestType type, float x, float y, int count, Color accent)
        {
            var button = ActionButton(transform, x, y, 474, 90,
                $"Abrir ×{count}\n{count * ChestService.Price} gemas");
            button.name = $"Chest_{type}_{count}";
            button.image.color = accent;
            button.onClick.AddListener(() => OpenChest(type, count));
            return button;
        }

        private void OpenChest(ChestType type, int count)
        {
            if (opening.IsPlaying || overlay.gameObject.activeSelf) return;
            if (!ChestService.TryOpen(heroDatabase, type, count, out var rewards, out var error))
            {
                notice.text = error;
                return;
            }

            int pieces = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                card.group.gameObject.SetActive(i < rewards.Length);
                if (i >= rewards.Length) continue;
                if (rewards[i].Kind == HeroRewardKind.Piece || rewards[i].Kind == HeroRewardKind.Evolved)
                    pieces++;
                ShowReward(card, rewards[i]);
                var rect = (RectTransform)card.group.transform;
                rect.anchoredPosition = count == 1 ? Vector2.zero :
                    new Vector2(i % 2 == 0 ? -264 : 264, 470 - i / 2 * 230);
                rect.sizeDelta = count == 1 ? new Vector2(780, 380) : new Vector2(512, 214);
            }
            heading.text = type == ChestType.Heroes ? "Cofre de héroes" : "Cofre de equipo";
            string received = type == ChestType.Heroes ? $"Piezas de evolución +{pieces}" : $"Piezas de equipo +{count}";
            summary.text = $"{received}   ·   Saldo  {ResourceAmountFormatter.FormatAmount(SaveManager.Instance.CurrentSave.Gems)} gemas";
            opening.PlayChest(count, skipped =>
            {
                overlay.SetAsLastSibling();
                overlay.gameObject.SetActive(true);
                if (!skipped)
                {
                    StartCoroutine(Reveal(count));
                    return;
                }

                for (int i = 0; i < count; i++)
                    SetCardVisibility(cards[i], 1);
            });
        }

        private static void ShowReward(Card card, ChestReward reward)
        {
            bool hero = reward.Hero != null;
            Color color = hero ? RarityPalette.Text(reward.Rarity) : RarityPalette.Text(reward.Item.Rarity);
            card.border.color = color;
            card.name.color = color;
            card.name.text = hero ? reward.Hero.HeroName : reward.Equipment.DisplayName;
            card.icon.sprite = hero ? reward.Hero.Portrait : reward.Equipment.Icon;
            card.icon.enabled = card.icon.sprite != null;
            card.detail.text = !hero ? $"Equipo · Forja\n{EquipmentUIFormatter.FormatRarity(reward.Item.Rarity)}" : reward.Kind switch
            {
                HeroRewardKind.Unlocked => $"Nuevo héroe\n{RarityPalette.HeroLabel(reward.Rarity)}",
                HeroRewardKind.Evolved => $"+1 pieza\nEvolución a {RarityPalette.HeroLabel(reward.Rarity)}",
                HeroRewardKind.Gems => $"Rareza máxima\n+{HeroDefinition.MaxRarityCompensation} gemas",
                _ => $"+1 pieza de evolución\n{reward.Pieces}/{HeroDefinition.PiecesPerEvolution}"
            };
        }

        private IEnumerator Reveal(int count)
        {
            float elapsed = 0;
            while (overlay.gameObject.activeSelf)
            {
                for (int i = 0; i < count; i++)
                {
                    float t = Mathf.Clamp01((elapsed - i * .055f) / .18f);
                    SetCardVisibility(cards[i], t);
                }
                if (elapsed >= (count - 1) * .055f + .18f) yield break;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        private static void SetCardVisibility(Card card, float progress)
        {
            card.group.alpha = progress;
            card.group.transform.localScale = Vector3.one * Mathf.Lerp(.82f, 1, progress);
        }

        private void BuildResults()
        {
            overlay = Rect(transform.parent.parent, 0, 0, 1080, 1052);
            overlay.name = "ChestResults";
            overlay.gameObject.SetActive(false);
            overlay.gameObject.AddComponent<Image>().color = new Color32(5, 15, 25, 215);
            panel = Frame(overlay, 0, 0, 1080, 1052, Navy).rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(1080, 1510);
            heading = Label(panel, "", 20, 8, 1040, 65, 54, Gold);
            summary = Label(panel, "", 20, 74, 1040, 50, 34, Cream);
            for (int i = 0; i < cards.Length; i++)
            {
                var rect = Rect(panel, 0, 0, 1080, 1052);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                var card = new Card { group = rect.gameObject.AddComponent<CanvasGroup>() };
                card.border = rect.gameObject.AddComponent<Image>();
                card.border.sprite = frame;
                card.border.type = Image.Type.Sliced;
                Frame(rect, 10, 24, 1060, 1004, Slate);
                card.icon = Icon(rect, null, 30, 122, 330, 808);
                card.name = Label(rect, "", 364, 50, 680, 446, 36, Cream);
                card.detail = Label(rect, "", 364, 496, 680, 490, 29, Cream);
                cards[i] = card;
            }
            ActionButton(panel, 244, 950, 592, 82, "Continuar").onClick.AddListener(DismissResults);
        }

        private void DismissResults()
        {
            StopAllCoroutines();
            overlay.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!overlay.gameObject.activeSelf) return;
            var size = overlay.rect.size;
            panel.localScale = Vector3.one * Mathf.Min(1, size.x / 1080, size.y / 1510);
        }

        // Anchor to the reference layout so the shop follows the available menu height.
        private static RectTransform Rect(Transform parent, float x, float y, float width, float height)
        {
            var obj = new GameObject("Shop", typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x / 1080, 1 - (y + height) / 1052);
            rect.anchorMax = new Vector2((x + width) / 1080, 1 - y / 1052);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Image Frame(Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = Rect(parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = frame;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private static Image Icon(Transform parent, Sprite sprite, float x, float y, float width, float height)
        {
            var image = Rect(parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Label(Transform parent, string text, float x, float y, float width, float height,
            float fontSize, Color color)
        {
            var rect = Rect(parent, x, y, width, height);
            var label = Instantiate(template, rect);
            label.gameObject.SetActive(true);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.rectTransform.localScale = Vector3.one;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = fontSize;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.color = color;
            label.text = text;
            return label;
        }

        private Button ActionButton(Transform parent, float x, float y, float width, float height, string text)
        {
            var image = Frame(parent, x, y, width, height, Gold);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label(image.transform, text, 12, 40, 1056, 972, 40, Navy);
            return button;
        }
    }
}
