using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Fortress.Barracks;
using IdleHeroFortress.UI.Framework;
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
        [SerializeField] private TMP_Text collectionTitle;
        [SerializeField] private BarracksScreen barracks;
        [SerializeField] private HeroEquipmentScreen equipmentScreen;
        [SerializeField] private GameObject details;
        private HeroCatalogPopup catalog;

        private void OnEnable()
        {
            if (catalog == null && heroDatabase != null && collectionTitle != null && rosterCountText != null && barracks != null)
                catalog = new HeroCatalogPopup(heroDatabase, collectionTitle, rosterCountText, barracks.transform);
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Subscribe<HeroStateChangedEvent>(HandleHeroReward);
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
            UpgradeBatch.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            catalog?.Close();
            ShowDetails(false);
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Unsubscribe<HeroStateChangedEvent>(HandleHeroReward);
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
            UpgradeBatch.Changed -= Refresh;
        }

        public void Refresh()
        {
            if (heroDatabase == null || contentParent == null || entryPrefab == null) return;
            ClearEntries();

            SaveData saveData = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            ArmyManager army = ArmyManager.Instance;
            int selectedCount = army?.GetSelectedHeroIds().Count ?? 0;
            int max = army?.MaxRosterSize ?? ArmySaveData.DefaultMaxRosterSize;
            bool rosterFull = selectedCount >= max;

            int? slot = barracks?.ChoosingSlot;
            if (collectionTitle != null)
                collectionTitle.text = slot.HasValue ? $"Elegir para el puesto {slot.Value + 1}" : "Mis héroes";
            if (rosterCountText != null) rosterCountText.text = $"{selectedCount}/{max} en combate";
            catalog?.Refresh(saveData);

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
                    !rosterFull,
                    OpenEquipment,
                    slot.HasValue,
                    slot.HasValue && slot.Value < selectedCount);
            }
        }

        private void ClearEntries()
        {
            for (int i = contentParent.childCount - 1; i >= 0; i--)
            {
                GameObject previous = contentParent.GetChild(i).gameObject;
                previous.SetActive(false);
                Destroy(previous);
            }
        }

        private static int GetHeroLevel(SaveData saveData, string heroId)
        {
            HeroProgressData progress = saveData?.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void OnHeroSelected(HeroDefinition hero)
        {
            bool sameHero = heroSelectionManager?.SelectedHeroDefinition == hero;
            heroSelectionManager?.SelectHeroDefinition(hero);
            if (details != null) ShowDetails(!sameHero || !details.activeSelf);
        }

        private void ShowDetails(bool visible)
        {
            if (details == null) return;
            details.SetActive(visible);
            var panel = (RectTransform)transform;
            Vector2 offset = panel.offsetMin;
            offset.y = visible ? ((RectTransform)details.transform).sizeDelta.y + 10f : 0f;
            panel.offsetMin = offset;
        }

        private void OpenEquipment(HeroDefinition hero)
        {
            heroSelectionManager?.SelectHeroDefinition(hero);
            if (equipmentScreen != null && equipmentScreen.SetHero(hero))
                ScreenManager.Instance?.OpenScreen(equipmentScreen.ScreenId);
        }

        private void OnHeroUpgradeRequested(HeroDefinition hero)
        {
            if (heroUpgradeSystem == null)
            {
                Debug.LogError("[HeroCollectionPanelUI] HeroUpgradeSystem is not assigned.", this);
                return;
            }
            heroUpgradeSystem.TryUpgradeHero(hero, UpgradeBatch.Quantity);
        }

        private void OnHeroRosterToggleRequested(HeroDefinition hero)
        {
            if (hero == null || ArmyManager.Instance == null) return;
            if (barracks?.ChoosingSlot is int slot)
            {
                bool assigned = slot == ArmyManager.Instance.GetFirstEmptySlotIndex()
                    ? ArmyManager.Instance.AddHeroToRoster(hero.HeroId)
                    : ArmyManager.Instance.ReplaceHeroInSlot(hero.HeroId, slot);
                if (assigned) barracks.ShowArmyTab();
                return;
            }
            ArmyManager.Instance.ToggleHeroInRoster(hero.HeroId);
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent eventData) => Refresh();
        private void HandleHeroReward(HeroStateChangedEvent change)
        {
            if (change.Reason == HeroStateChangeReason.Reward) Refresh();
        }
        private void HandleArmyChanged(ArmyChangedEvent eventData) => Refresh();
    }
}
