using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class HeroCollectionPanelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private HeroSelectionManager heroSelectionManager;
        [SerializeField] private HeroUpgradeSystem heroUpgradeSystem;

        [Header("UI")]
        [SerializeField] private Transform contentParent;
        [SerializeField] private HeroCollectionEntryUI entryPrefab;
        [SerializeField] private TMP_Text rosterCountText;

        private void OnEnable()
        {
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        private void Start() => Refresh();

        public void Refresh()
        {
            if (heroDatabase == null || contentParent == null || entryPrefab == null) return;
            ClearEntries();

            SaveData saveData = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            ArmyManager army = ArmyManager.Instance;
            int selectedCount = army?.GetSelectedHeroIds().Count ?? 0;
            int max = army?.MaxRosterSize ?? ArmySaveData.DefaultMaxRosterSize;
            bool rosterFull = selectedCount >= max;

            if (rosterCountText != null) rosterCountText.text = $"Expedition Heroes: {selectedCount}/{max}";

            foreach (HeroDefinition hero in heroDatabase.Heroes)
            {
                if (hero == null) continue;
                if (saveData?.UnlockedHeroes.Contains(hero.HeroId) != true) continue;
                bool selected = army != null && army.IsHeroInActiveArmy(hero.HeroId);
                HeroCollectionEntryUI entry = Instantiate(entryPrefab, contentParent);
                entry.Initialize(
                    hero,
                    GetHeroLevel(saveData, hero.HeroId),
                    OnHeroSelected,
                    OnHeroUpgradeRequested,
                    OnHeroRosterToggleRequested,
                    selected,
                    !rosterFull);
            }
        }

        private void ClearEntries()
        {
            for (int i = contentParent.childCount - 1; i >= 0; i--)
                Destroy(contentParent.GetChild(i).gameObject);
        }

        private static int GetHeroLevel(SaveData saveData, string heroId)
        {
            HeroProgressData progress = saveData?.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void OnHeroSelected(HeroDefinition hero) => heroSelectionManager?.SelectHeroDefinition(hero);

        private void OnHeroUpgradeRequested(HeroDefinition hero)
        {
            if (heroUpgradeSystem == null)
            {
                Debug.LogError("[HeroCollectionPanelUI] HeroUpgradeSystem is not assigned.", this);
                return;
            }
            heroUpgradeSystem.TryUpgradeHero(hero);
        }

        private void OnHeroRosterToggleRequested(HeroDefinition hero)
        {
            if (hero == null || ArmyManager.Instance == null) return;
            ArmyManager.Instance.ToggleHeroInRoster(hero.HeroId);
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent eventData) => Refresh();
        private void HandleArmyChanged(ArmyChangedEvent eventData) => Refresh();
    }
}
