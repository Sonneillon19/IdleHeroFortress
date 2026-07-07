using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class HeroCollectionPanelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private HeroSelectionManager heroSelectionManager;

        [Header("UI")]
        [SerializeField] private Transform contentParent;
        [SerializeField] private HeroCollectionEntryUI entryPrefab;

        private void OnEnable()
        {
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
        }

        private void Start()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (heroDatabase == null || contentParent == null || entryPrefab == null)
                return;

            ClearEntries();

            SaveData saveData = SaveManager.Instance != null
                ? SaveManager.Instance.CurrentSave
                : null;

            foreach (HeroDefinition hero in heroDatabase.Heroes)
            {
                if (hero == null)
                    continue;

                // Temporal para pruebas: mostrar todos los heroes, incluso los que no estan desbloqueados.
                // if (!IsHeroUnlocked(saveData, hero.HeroId))
                //     continue;

                int level = GetHeroLevel(saveData, hero.HeroId);

                HeroCollectionEntryUI entry = Instantiate(entryPrefab, contentParent);

                entry.Initialize(
                    hero,
                    level,
                    OnHeroSelected
                );
            }
        }

        private void ClearEntries()
        {
            if (contentParent == null)
                return;

            for (int i = contentParent.childCount - 1; i >= 0; i--)
            {
                Destroy(contentParent.GetChild(i).gameObject);
            }
        }

        private bool IsHeroUnlocked(SaveData saveData, string heroId)
        {
            if (saveData == null)
                return false;

            return saveData.UnlockedHeroes.Contains(heroId);
        }

        private int GetHeroLevel(SaveData saveData, string heroId)
        {
            if (saveData == null)
                return 1;

            HeroProgressData progress = saveData.GetOrCreateHeroProgress(heroId);

            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void OnHeroSelected(HeroDefinition heroDefinition)
        {
            if (heroSelectionManager == null)
                return;

            heroSelectionManager.SelectHeroDefinition(heroDefinition);
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent eventData)
        {
            Refresh();
        }
    }
}
