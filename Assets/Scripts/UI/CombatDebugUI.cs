using System.Collections;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Formatting;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class CombatDebugUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private Texture2D profileAtlas;
        [SerializeField] private Texture2D territoryOutfits;
        [SerializeField] private Texture2D territoryFrames;
        [SerializeField] private Equipment.HeroEquipmentScreen equipmentScreen;

        [Header("Labels")]
        [SerializeField] private TMP_Text territoryText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Image territoryFrame;
        [SerializeField] private Image goldFrame;
        [SerializeField] private Image goldIcon;
        private TMP_Text gemsText;
        [SerializeField] private string wavePrefix = "Wave: ";
        [SerializeField] private string goldPrefix = "Gold: ";

        [Header("Wave Text Feedback")]
        [SerializeField] private bool animateWaveText = true;
        [Min(0.05f)] [SerializeField] private float wavePulseDuration = 0.28f;
        [Range(1f, 1.5f)] [SerializeField] private float wavePulseScale = 1.18f;
        [SerializeField] private Color regularWaveColor = Color.white;
        [SerializeField] private Color bossWaveColor = new Color(1f, 0.45f, 0.2f, 1f);

        [Header("Enemy Counter")]
        [Tooltip("Refreshes the visible alive-enemy count because registry changes are scene-local and frequent.")]
        [Min(0.05f)]
        [SerializeField] private float enemyRefreshInterval = 0.2f;
        [SerializeField] private bool appendEncounterRemaining;

        private float enemyRefreshTimer;
        private Coroutine wavePulseRoutine;
        private Coroutine travelRoutine;
        private CanvasGroup travelBanner;
        private TMP_Text travelTitle;
        private Vector3 waveBaseScale = Vector3.one;
        private Color waveBaseColor = Color.white;

        private void Awake()
        {
            if (territoryFrame != null && goldFrame != null && goldIcon != null)
            {
                BuildResourceBar();
                BuildTravelBanner();
            }

            if (waveText != null)
            {
                waveBaseScale = waveText.rectTransform.localScale;
                waveBaseColor = waveText.color;
                regularWaveColor = waveBaseColor;
            }
        }

        private void BuildResourceBar()
        {
            Place(territoryFrame.rectTransform, 246, 384);
            Place(goldFrame.rectTransform, 640, 222);
            Place(goldIcon.rectTransform, 650, 40, 40);
            PlaceLabel(territoryText, 251, 210);
            PlaceLabel(waveText, 463, 162);
            PlaceLabel(goldText, 692, 164);
            territoryText.fontSizeMax = 28;
            waveText.fontSizeMax = 28;
            var icon = territoryFrame.transform.parent.Find("TerritoryIcon");
            if (icon != null) icon.gameObject.SetActive(false);

            var gemsFrame = Instantiate(goldFrame, goldFrame.transform.parent);
            gemsFrame.name = "GemsFrame";
            Place(gemsFrame.rectTransform, 872, 192);
            gemsText = Instantiate(goldText, goldText.transform.parent);
            gemsText.name = "Gems";
            gemsText.color = new Color32(118, 225, 255, 255);
            PlaceLabel(gemsText, 920, 138);

            var gem = new GameObject("Gem", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            gem.gameObject.layer = gemsFrame.gameObject.layer;
            gem.transform.SetParent(gemsFrame.transform, false);
            gem.rectTransform.anchorMin = gem.rectTransform.anchorMax = new Vector2(0, .5f);
            gem.rectTransform.anchoredPosition = new Vector2(30, 0);
            gem.rectTransform.sizeDelta = new Vector2(29, 29);
            gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            gem.color = gemsText.color;
            gem.raycastTarget = false;
        }

        private void BuildTravelBanner()
        {
            var shade = Instantiate(territoryFrame, territoryFrame.transform.parent);
            shade.name = "TerritoryArrival";
            shade.sprite = null;
            shade.type = Image.Type.Simple;
            shade.color = new Color32(16, 33, 50, 230);
            shade.raycastTarget = false;
            Place(shade.rectTransform, 0, 1080, ResponsiveCombatLayout.CombatHeight);
            shade.rectTransform.anchoredPosition = new Vector2(0, -ResponsiveCombatLayout.CombatHeight / 2);
            shade.transform.SetAsFirstSibling();
            travelBanner = shade.gameObject.AddComponent<CanvasGroup>();
            travelBanner.blocksRaycasts = false;
            travelTitle = Instantiate(territoryText, shade.transform);
            travelTitle.rectTransform.anchorMin = travelTitle.rectTransform.anchorMax = new Vector2(.5f, .5f);
            travelTitle.rectTransform.pivot = new Vector2(.5f, .5f);
            travelTitle.rectTransform.sizeDelta = new Vector2(980, 140);
            travelTitle.rectTransform.anchoredPosition = Vector2.zero;
            travelTitle.alignment = TextAlignmentOptions.Center;
            travelTitle.fontSizeMax = 60;
            travelTitle.fontSizeMin = 30;
            travelTitle.color = new Color32(255, 206, 106, 255);
            shade.gameObject.SetActive(false);
        }

        private static void PlaceLabel(TMP_Text label, float x, float width)
        {
            Place(label.rectTransform, x, width, 75);
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 32;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
        }

        private static void Place(RectTransform rect, float x, float width, float height = 90)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -59);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Subscribe<HeroStateChangedEvent>(OnStoryRecruit);
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<WaveProgressChangedEvent>(OnWaveProgressChanged);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<TerritoryChangedEvent>(OnTerritoryChanged);
            EventBus.Unsubscribe<HeroStateChangedEvent>(OnStoryRecruit);

            if (wavePulseRoutine != null)
                StopCoroutine(wavePulseRoutine);

            HideTravelBanner();
            ResetWaveTextVisual();
        }

        private void Start()
        {
            if (profileAtlas != null && equipmentScreen != null && ScreenManager.Instance != null)
            {
                var profile = CreateMenu<ProfileScreen>();
                profile.Build(profileAtlas, territoryOutfits, territoryFrames, territoryFrame, territoryText, equipmentScreen);
                ScreenManager.Instance.RegisterScreen(profile);
                var rewards = CreateMenu<WaveRewardsScreen>();
                rewards.Build(territoryText, territoryOutfits, territoryFrames);
                ScreenManager.Instance.RegisterScreen(rewards);
            }
            RefreshAll();
        }

        private T CreateMenu<T>() where T : UIScreen
        {
            var screen = new GameObject(typeof(T).Name, typeof(RectTransform));
            var layout = (RectTransform)screen.transform;
            var template = (RectTransform)equipmentScreen.transform;
            layout.SetParent(template.parent, false);
            layout.anchorMin = template.anchorMin;
            layout.anchorMax = template.anchorMax;
            layout.offsetMin = template.offsetMin;
            layout.offsetMax = template.offsetMax;
            return screen.AddComponent<T>();
        }

        private void Update()
        {
            enemyRefreshTimer += Time.unscaledDeltaTime;
            if (enemyRefreshTimer < enemyRefreshInterval)
                return;

            enemyRefreshTimer = 0f;
            UpdateEnemyCount();
        }

        private void OnGoldChanged(GoldChangedEvent eventData)
        {
            UpdateGold(eventData.NewGold);
        }

        private void OnWaveProgressChanged(WaveProgressChangedEvent eventData)
        {
            if (waveText != null)
                waveText.text = $"{wavePrefix}{eventData.Wave}";

            UpdateEnemyCount();
            UpdateGoldFromSave();
            UpdateGems(SaveManager.Instance?.CurrentSave?.Gems ?? 0);
        }

        private void OnResourceChanged(ResourceChangedEvent change)
        {
            if (change.ResourceType == ResourceType.Gems)
                UpdateGems((int)change.NewAmount);
        }

        private void UpdateGems(int gems)
        {
            if (gemsText != null)
                gemsText.text = ResourceAmountFormatter.FormatAmount(gems);
        }

        private void OnWaveStarted(WaveStartedEvent eventData)
        {
            if (waveText == null)
                return;

            waveText.text = $"{wavePrefix}{eventData.WaveNumber}";
            bool isBossWave = waveManager != null && waveManager.IsBossWave;
            waveText.color = isBossWave ? bossWaveColor : regularWaveColor;

            if (!animateWaveText)
                return;

            if (wavePulseRoutine != null)
                StopCoroutine(wavePulseRoutine);

            wavePulseRoutine = StartCoroutine(WavePulseRoutine());
        }

        private IEnumerator WavePulseRoutine()
        {
            RectTransform rect = waveText.rectTransform;
            float elapsed = 0f;
            Vector3 peakScale = waveBaseScale * wavePulseScale;

            while (elapsed < wavePulseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / wavePulseDuration);
                float pulse = Mathf.Sin(normalized * Mathf.PI);
                rect.localScale = Vector3.LerpUnclamped(waveBaseScale, peakScale, pulse);
                yield return null;
            }

            rect.localScale = waveBaseScale;
            wavePulseRoutine = null;
        }

        private void RefreshAll()
        {
            UpdateTerritory();
            UpdateWaveInfo();
            UpdateEnemyCount();
            UpdateGoldFromSave();
            UpdateGems(SaveManager.Instance?.CurrentSave?.Gems ?? 0);
        }

        private void OnTerritoryChanged(TerritoryChangedEvent change)
        {
            UpdateTerritory();
            HideTravelBanner();
            if (travelBanner == null || string.IsNullOrEmpty(change.PreviousTerritoryId) ||
                change.PreviousTerritoryId == change.NewTerritoryId) return;

            travelTitle.text = territoryText.text;
            travelRoutine = StartCoroutine(ShowArrival());
        }

        private void OnStoryRecruit(HeroStateChangedEvent change)
        {
            if (change.Detail != "StoryRecruit" || travelBanner == null) return;
            var hero = FindAnyObjectByType<Characters.HeroSpawner>()?.Database?.GetHeroById(change.HeroId);
            if (hero == null) return;
            HideTravelBanner();
            bool deployed = SaveManager.Instance.CurrentSave.Army.ContainsHero(hero.HeroId);
            travelTitle.text = $"{hero.HeroName}\n{(deployed ? "Se une al ejército" : "Disponible en Héroes")}";
            travelRoutine = StartCoroutine(ShowArrival(2.5f));
        }

        private IEnumerator ShowArrival(float duration = 1.1f)
        {
            travelBanner.gameObject.SetActive(true);
            float elapsed = 0;
            while (elapsed < duration)
            {
                float appear = Mathf.Clamp01(elapsed / .16f);
                float disappear = Mathf.Clamp01((duration - elapsed) / .36f);
                travelBanner.alpha = Mathf.Min(appear, disappear);
                travelTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(.92f, 1, appear);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            travelBanner.gameObject.SetActive(false);
            travelRoutine = null;
        }

        private void HideTravelBanner()
        {
            if (travelRoutine != null) StopCoroutine(travelRoutine);
            travelRoutine = null;
            if (travelBanner != null) travelBanner.gameObject.SetActive(false);
        }

        private void UpdateTerritory()
        {
            if (territoryText != null)
                territoryText.text = TerritoryManager.Instance?.ActiveTerritory?.DisplayName ?? "—";
        }

        private void UpdateWaveInfo()
        {
            if (waveManager == null)
                return;

            if (waveText != null)
            {
                waveText.text = $"{wavePrefix}{waveManager.CurrentWave}";
                waveText.color = waveManager.IsBossWave ? bossWaveColor : regularWaveColor;
            }
        }

        private void UpdateEnemyCount()
        {
            if (enemiesText == null)
                return;

            int alive = CountAliveEnemies();

            if (appendEncounterRemaining && waveManager != null)
                enemiesText.text = $"Alive: {alive} | Remaining: {waveManager.EnemiesRemainingThisWave}";
            else
                enemiesText.text = $"Enemies: {alive}";
        }

        private static int CountAliveEnemies()
        {
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null)
                return 0;

            int alive = 0;
            var enemies = registry.Enemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthComponent enemy = enemies[i];
                if (enemy != null && enemy.isActiveAndEnabled && enemy.IsAlive)
                    alive++;
            }

            return alive;
        }

        private void UpdateGoldFromSave()
        {
            long gold = 0;

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                gold = SaveManager.Instance.CurrentSave.Gold;

            UpdateGold(gold);
        }

        private void UpdateGold(long goldAmount)
        {
            if (goldText != null)
                goldText.text = $"{goldPrefix}{ResourceAmountFormatter.FormatAmount(goldAmount)}";
        }

        private void ResetWaveTextVisual()
        {
            if (waveText == null)
                return;

            waveText.rectTransform.localScale = waveBaseScale;
            waveText.color = waveBaseColor;
        }
    }
}
