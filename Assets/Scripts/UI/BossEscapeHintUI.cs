using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Fortress;
using IdleHeroFortress.UI.Fortress.Barracks;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class BossEscapeHintUI : MonoBehaviour
    {
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private HeroEquipmentScreen equipmentScreen;
        [SerializeField] private Button buttonTemplate;
        [SerializeField] private TMP_Text textTemplate;
        [SerializeField] private float displaySeconds = 18f;

        private GameObject panel;
        private TMP_Text headline;
        private TMP_Text status;
        private SaveData shownFor;
        private string territoryId;
        private int bossWave;
        private int lastWave;
        private float remaining;

        private void Awake()
        {
            if (buttonTemplate == null || textTemplate == null)
                return;

            panel = new GameObject("Aviso de jefe", typeof(RectTransform), typeof(Image));
            panel.layer = gameObject.layer;
            var rect = (RectTransform)panel.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(.03f, 1f);
            rect.anchorMax = new Vector2(.97f, 1f);
            rect.offsetMin = new Vector2(0f, -ResponsiveCombatLayout.CombatHeight + 16f);
            rect.offsetMax = new Vector2(0f, -ResponsiveCombatLayout.CombatHeight + 250f);
            Image frame = panel.GetComponent<Image>();
            frame.sprite = buttonTemplate.image.sprite;
            frame.type = Image.Type.Sliced;
            frame.color = new Color32(24, 46, 64, 249);
            frame.raycastTarget = false;

            headline = CreateLabel("Jefe", new Color32(255, 179, 83, 255), 39f,
                new Vector2(.04f, .71f), new Vector2(.90f, .97f));
            status = CreateLabel("Oleadas", new Color32(255, 240, 212, 255), 31f,
                new Vector2(.03f, .43f), new Vector2(.97f, .71f));
            CreateButton("Mejorar héroes", OpenHeroes, new Vector2(.025f, .07f), new Vector2(.49f, .40f), true);
            CreateButton("Revisar equipo", OpenEquipment, new Vector2(.51f, .07f), new Vector2(.975f, .40f), false);
            CreateButton("×", Dismiss, new Vector2(.905f, .70f), new Vector2(.98f, .97f), false);
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BossEscapedEvent>(OnBossEscaped);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BossEscapedEvent>(OnBossEscaped);
            Dismiss();
        }

        private void OnBossEscaped(BossEscapedEvent evt)
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            TerritoryProgressData progress = TerritoryManager.Instance?.ActiveProgress;
            if (panel == null || save == null || save.FirstBossEscapeHintShown ||
                progress == null || progress.TerritoryId != evt.TerritoryId ||
                !progress.IsFarming || progress.BlockedBossWave != evt.BossWave)
                return;

            bossWave = evt.BossWave;
            territoryId = evt.TerritoryId;
            shownFor = save;
            remaining = displaySeconds;
            lastWave = 0;
            headline.text = string.IsNullOrWhiteSpace(evt.BossName) ? "¡El jefe escapó!" : $"¡Escapó {evt.BossName}!";
        }

        private void Update()
        {
            if (shownFor == null) return;
            TerritoryProgressData progress = TerritoryManager.Instance?.ActiveProgress;
            if (shownFor != SaveManager.Instance?.CurrentSave || progress == null ||
                progress.TerritoryId != territoryId || !progress.IsFarming || progress.BlockedBossWave != bossWave)
            {
                Dismiss();
                return;
            }

            UIScreen screen = ScreenManager.Instance?.CurrentScreen;
            bool visible = !shownFor.FirstRunTutorialPending && screen != null &&
                screen.ScreenId != "offline_progress" && screen.ScreenId != DeveloperTools.DeveloperToolsScreen.Id;
            panel.SetActive(visible);
            if (!visible) return;

            if (!shownFor.FirstBossEscapeHintShown)
            {
                shownFor.FirstBossEscapeHintShown = true;
                SaveManager.Instance.TrySave(logSuccess: false);
            }
            if (lastWave != progress.CurrentWave)
            {
                lastWave = progress.CurrentWave;
                status.text = lastWave == bossWave
                    ? $"Nuevo intento en la oleada {bossWave}  ·  Farmeo en la {progress.FarmWave}"
                    : $"Reuniendo oro en la oleada {progress.FarmWave}  ·  Jefe pendiente en la {bossWave}";
            }
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f) Dismiss();
        }

        private void OpenHeroes()
        {
            var screens = ScreenManager.Instance;
            if (screens?.OpenScreen(FortressHubScreen.BarracksScreenId, false) == true &&
                screens.CurrentScreen is BarracksScreen barracks)
            {
                barracks.ShowHeroesTab();
                Dismiss();
            }
        }

        private void OpenEquipment()
        {
            var army = ArmyManager.Instance;
            var selection = HeroSelectionManager.Instance;
            HeroDefinition hero = selection?.SelectedHeroDefinition;
            if (hero == null || army?.IsHeroInActiveArmy(hero.HeroId) != true)
            {
                var roster = army?.GetSelectedHeroIds();
                hero = roster?.Count > 0 ? heroDatabase?.GetHeroById(roster[0]) : null;
            }
            if (hero == null || equipmentScreen == null)
            {
                OpenHeroes();
                return;
            }

            selection?.SelectHeroDefinition(hero);
            if (equipmentScreen.SetHero(hero) && ScreenManager.Instance?.OpenScreen(equipmentScreen.ScreenId, false) == true)
                Dismiss();
        }

        private void Dismiss()
        {
            shownFor = null;
            if (panel != null) panel.SetActive(false);
        }

        private TMP_Text CreateLabel(string labelName, Color color, float maxSize, Vector2 min, Vector2 max)
        {
            TMP_Text label = Instantiate(textTemplate, panel.transform);
            label.name = labelName;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = maxSize;
            label.raycastTarget = false;
            Place(label.rectTransform, min, max);
            return label;
        }

        private void CreateButton(string caption, UnityEngine.Events.UnityAction action, Vector2 min, Vector2 max, bool primary)
        {
            Button button = Instantiate(buttonTemplate, panel.transform);
            button.name = caption;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            button.image.color = primary ? new Color32(255, 197, 94, 255) : new Color32(57, 108, 139, 255);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = caption;
            label.color = primary ? new Color32(45, 35, 24, 255) : Color.white;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 32f;
            Place((RectTransform)button.transform, min, max);
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
