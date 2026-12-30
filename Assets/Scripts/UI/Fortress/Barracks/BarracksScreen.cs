using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    /// <summary>
    /// Barracks building screen.
    /// Hosts the first real Fortress module: Active Army + Hero Collection.
    /// </summary>
    public sealed class BarracksScreen : UIScreen
    {
        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private string title = "Barracks";
        [SerializeField] private TMP_Text descriptionText;

        [Header("Tabs")]
        [SerializeField] private GameObject armyTabRoot;
        [SerializeField] private GameObject heroesTabRoot;
        [SerializeField] private bool openArmyTabByDefault = true;
        [SerializeField] private Image armyTabBackground;
        [SerializeField] private Image heroesTabBackground;

        [Header("Tab Controllers")]
        [SerializeField] private BarracksArmyTabUI armyTab;
        [SerializeField] private BarracksHeroesTabUI heroesTab;

        public bool ShowingArmy { get; private set; }
        internal RectTransform ArmyButton => armyTabBackground?.rectTransform;
        internal RectTransform HeroesButton => heroesTabBackground?.rectTransform;
        public int? ChoosingSlot { get; private set; }

        protected override void OnOpen()
        {
            if (openArmyTabByDefault)
                ShowArmyTab();
            else
                ShowHeroesTab();
        }

        protected override void OnRefresh()
        {
            if (titleText != null)
                titleText.text = title;

            if (descriptionText != null)
                descriptionText.text = "Manage your active army and hero collection.";
        }

        public void ShowArmyTab()
        {
            ChoosingSlot = null;
            ShowingArmy = true;
            UpdateTabStyle(armyTabBackground, true);
            UpdateTabStyle(heroesTabBackground, false);
            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(false);

            if (armyTabRoot != null)
                armyTabRoot.SetActive(true);
        }

        public void ShowHeroesTab() => ShowCollection(null);

        public void ChooseHero(int slotIndex) => ShowCollection(slotIndex);

        private void ShowCollection(int? slotIndex)
        {
            ChoosingSlot = slotIndex;
            ShowingArmy = false;
            UpdateTabStyle(armyTabBackground, false);
            UpdateTabStyle(heroesTabBackground, true);
            if (armyTabRoot != null)
                armyTabRoot.SetActive(false);

            bool alreadyVisible = heroesTabRoot != null && heroesTabRoot.activeInHierarchy;
            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(true);

            if (heroesTab != null)
                heroesTab.Refresh();
            else if (alreadyVisible)
                heroesTabRoot?.GetComponentInChildren<HeroCollectionPanelUI>()?.Refresh();
        }

        private static void UpdateTabStyle(Image background, bool selected)
        {
            if (background == null)
                return;

            background.color = selected ? new Color32(255, 196, 71, 255) : new Color32(56, 89, 112, 255);
            TMP_Text label = background.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.color = selected ? new Color32(20, 36, 54, 255) : new Color32(255, 241, 214, 255);
                label.fontStyle = FontStyles.Bold;
            }
        }
    }
}
