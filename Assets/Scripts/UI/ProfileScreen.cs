using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Formatting;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class ProfileScreen : UIScreen
    {
        public override string ScreenId => "profile";
        private static readonly Color Ink = new Color32(21, 40, 55, 255);
        private static readonly Color Gold = new Color32(255, 199, 82, 255);
        private static readonly Color Panel = new Color32(53, 81, 102, 255);
        private static readonly Color Cream = new Color32(255, 241, 214, 255);
        private static readonly EquipmentSlot[] Slots =
        {
            EquipmentSlot.Weapon, EquipmentSlot.Helmet, EquipmentSlot.Armor,
            EquipmentSlot.Gloves, EquipmentSlot.Boots, EquipmentSlot.Accessory
        };

        private Texture2D atlas;
        private Texture2D territoryOutfits;
        private RawImage portraitFrame;
        private RawImage framePreview;
        private TMP_Text frameName;
        private ProfilePicker picker;
        private TMP_Text template;
        private HeroEquipmentScreen equipmentScreen;
        private Button shortcut;
        private TMP_Text shortcutName;
        private RawImage portrait;
        private RawImage avatar;
        private TMP_InputField nameField;
        private TMP_Text level;
        private TMP_Text outfit;
        private TMP_Text power;
        private readonly Image[] pieces = new Image[Slots.Length];
        private SaveData Save => SaveManager.Instance?.CurrentSave;

        internal void Build(Texture2D texture, Texture2D outfits, Texture2D frames, Image frame, TMP_Text label, HeroEquipmentScreen equipment)
        {
            atlas = texture;
            territoryOutfits = outfits;
            template = label;
            equipmentScreen = equipment;
            var header = Instantiate(frame, frame.transform.parent);
            header.name = "ProfileShortcut";
            header.rectTransform.anchoredPosition = new Vector2(16, -59);
            header.rectTransform.sizeDelta = new Vector2(220, 90);
            header.raycastTarget = true;
            shortcut = header.gameObject.AddComponent<Button>();
            shortcut.onClick.AddListener(() => ScreenManager.Instance.OpenScreen(ScreenId));
            portrait = Picture(header.transform, 11, 10, 70, 70);
            portraitFrame = Picture(header.transform, 2, 1, 88, 88);
            portraitFrame.texture = frames;
            shortcutName = Label(header.transform, "", 88, 5, 126, 80, 28);
            shortcutName.richText = false;

            var backdrop = gameObject.AddComponent<Image>();
            backdrop.color = Ink;
            Label(transform, "PERFIL", 24, 10, 1032, 82, 48).color = Gold;
            avatar = Picture(transform, 32, 110, 396, 396);
            Label(transform, "Nombre de perfil", 458, 98, 586, 48, 29);
            var field = Box(transform, "Nombre", 458, 148, 586, 84, Panel);
            nameField = field.gameObject.AddComponent<TMP_InputField>();
            nameField.textViewport = field.rectTransform;
            nameField.textComponent = Label(field.transform, "", 12, 4, 562, 76, 38);
            nameField.textComponent.richText = false;
            nameField.characterLimit = 16;
            nameField.lineType = TMP_InputField.LineType.SingleLine;
            nameField.onEndEdit.AddListener(ChangeName);
            level = Label(transform, "", 450, 244, 600, 110, 37);
            power = Label(transform, "", 450, 360, 600, 140, 36);

            ActionButton("Elegir aspecto", 32, 532, 490, () => picker.Open(ProfilePicker.Category.Appearance));
            outfit = ActionButton("", 548, 532, 496, () => picker.Open(ProfilePicker.Category.Outfit));
            frameName = ActionButton("", 32, 632, 490, () => picker.Open(ProfilePicker.Category.Frame));
            framePreview = Picture(transform, 544, 632, 88, 88);
            framePreview.texture = frames;
            Label(transform, "Equipo del perfil", 638, 640, 404, 68, 38);
            for (int i = 0; i < Slots.Length; i++)
            {
                var cell = Box(transform, Slots[i].ToString(), 32 + 172 * i, 722, 154, 146, Panel);
                var slot = Slots[i];
                cell.gameObject.AddComponent<Button>().onClick.AddListener(() => OpenEquipment(slot));
                pieces[i] = Box(cell.transform, "Icon", 29, 6, 96, 96, Color.white);
                pieces[i].raycastTarget = false;
                Label(cell.transform, EquipmentUIFormatter.SlotLabel(slot), 4, 100, 146, 40, 24);
            }
            ActionButton("Equipar piezas", 32, 896, 490, () => OpenEquipment(EquipmentSlot.None));
            ActionButton("Premios de oleada", 548, 896, 496, () => ScreenManager.Instance.OpenScreen(WaveRewardsScreen.Id));
            Label(transform, "El equipo de tu perfil se comparte con tus héroes.", 28, 996, 1024, 70, 29);
            picker = new ProfilePicker(transform, template, atlas, outfits, frames, RefreshShortcut);
            ScreenManager.Instance.CurrentScreenChanged += OnScreenChanged;
            OnScreenChanged(ScreenManager.Instance.CurrentScreen);
            RefreshShortcut();
        }

        protected override void OnOpen()
        {
            EventBus.Subscribe<FortressRatingChangedEvent>(OnRatingChanged);
        }

        protected override void OnClose()
        {
            picker?.Close();
            EventBus.Unsubscribe<FortressRatingChangedEvent>(OnRatingChanged);
        }

        protected override void OnRefresh()
        {
            var save = Save;
            if (save == null) return;
            RefreshShortcut();
            if (!nameField.isFocused) nameField.SetTextWithoutNotify(save.Profile.Name);
            var data = FortressRatingCalculator.Calculate(save);
            int waves = PlayerProfileData.RecordWaves(save);
            int next = FortressRatingCalculator.WavesPerLevel;
            level.text = $"Nivel {FortressRatingCalculator.ProfileLevel(save)}\nNuevas oleadas  {waves % next}/{next}";
            power.text = $"Poder de fortaleza  {ResourceAmountFormatter.FormatAmount(data.Total)}\nNivel  +{data.ProfileRating}   Equipo  +{data.EquipmentRating}";
            power.color = Gold;
            var equipment = EquipmentService.Instance;
            for (int i = 0; i < pieces.Length; i++)
            {
                var item = equipment?.GetEquippedItem(PlayerProfileData.EquipmentOwner, Slots[i]);
                pieces[i].sprite = item == null ? null : equipment.Database?.GetById(item.DefinitionId)?.Icon;
                pieces[i].enabled = pieces[i].sprite != null;
                pieces[i].preserveAspect = true;
            }
        }

        private void OnRatingChanged(FortressRatingChangedEvent change) => Refresh();

        private void OnScreenChanged(UIScreen screen)
        {
            shortcut.gameObject.SetActive(screen?.ScreenId != "developer_tools" && screen?.ScreenId != "offline_progress");
            RefreshShortcut();
        }

        private void RefreshShortcut()
        {
            var profile = Save?.Profile;
            if (profile == null) return;
            shortcutName.text = profile.Name;
            if (!WaveRewards.OwnsCosmetic(Save, profile.Outfit, false)) profile.Outfit = 0;
            if (!WaveRewards.OwnsCosmetic(Save, profile.Frame, true)) profile.Frame = 0;
            avatar.texture = portrait.texture = profile.Outfit < 2 ? atlas : territoryOutfits;
            float x = profile.Outfit % 2 * .5f;
            float y = profile.Appearance == 0 ? .5f : 0f;
            avatar.uvRect = new Rect(x, y, .5f, .5f);
            portrait.uvRect = new Rect(x + .105f, y + .21f, .29f, .29f);
            outfit.text = "Traje · " + WaveRewards.OutfitNames[profile.Outfit];
            frameName.text = "Marco · " + WaveRewards.FrameNames[profile.Frame];
            portraitFrame.enabled = framePreview.enabled = profile.Frame > 0;
            if (profile.Frame > 0)
                portraitFrame.uvRect = framePreview.uvRect = WaveRewardsScreen.FrameRect(profile.Frame);
        }

        private void ChangeName(string value)
        {
            var profile = Save?.Profile;
            if (profile == null) return;
            value = value.Replace("<", "").Replace(">", "").Trim();
            if (!string.IsNullOrWhiteSpace(value)) profile.Name = value;
            profile.EnsureDefaults();
            nameField.SetTextWithoutNotify(profile.Name);
            SaveManager.Instance.TrySave();
            RefreshShortcut();
        }

        private void OpenEquipment(EquipmentSlot slot)
        {
            if (!equipmentScreen.SetHero(PlayerProfileData.EquipmentOwner)) return;
            equipmentScreen.SelectSlot(slot);
            ScreenManager.Instance.OpenScreen(equipmentScreen.ScreenId);
        }

        private void OnDestroy()
        {
            if (ScreenManager.Instance != null)
                ScreenManager.Instance.CurrentScreenChanged -= OnScreenChanged;
            EventBus.Unsubscribe<FortressRatingChangedEvent>(OnRatingChanged);
            if (shortcut != null) Destroy(shortcut.gameObject);
        }

        private TMP_Text ActionButton(string text, int x, int y, int width, UnityEngine.Events.UnityAction action)
        {
            var box = Box(transform, "Action", x, y, width, 88, Gold);
            box.gameObject.AddComponent<Button>().onClick.AddListener(action);
            var caption = Label(box.transform, text, 8, 4, width - 16, 80, 34);
            caption.color = Ink;
            return caption;
        }

        private RawImage Picture(Transform parent, int x, int y, int width, int height)
        {
            var image = new GameObject("Avatar", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Place(image.rectTransform, parent, x, y, width, height);
            image.texture = atlas;
            image.raycastTarget = false;
            return image;
        }

        internal static Image Box(Transform parent, string name, int x, int y, int width, int height, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, x, y, width, height);
            image.color = color;
            return image;
        }

        private TMP_Text Label(Transform parent, string text, int x, int y, int width, int height, int size)
            => MakeLabel(template, parent, text, x, y, width, height, size);

        internal static TMP_Text MakeLabel(TMP_Text template, Transform parent, string text, int x, int y, int width, int height, int size)
        {
            var label = Instantiate(template, parent);
            Place(label.rectTransform, parent, x, y, width, height);
            label.text = text;
            label.color = Cream;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        internal static void Place(RectTransform rect, Transform parent, int x, int y, int width, int height)
        {
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
