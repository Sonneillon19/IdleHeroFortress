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
            ShowingArmy = true;
            UpdateTabStyle(armyTabBackground, true);
            UpdateTabStyle(heroesTabBackground, false);
            if (armyTabRoot != null)
                armyTabRoot.SetActive(true);

            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(false);

            if (armyTab != null)
                armyTab.Refresh();
        }

        public void ShowHeroesTab()
        {
            ShowingArmy = false;
            UpdateTabStyle(armyTabBackground, false);
            UpdateTabStyle(heroesTabBackground, true);
            if (armyTabRoot != null)
                armyTabRoot.SetActive(false);

            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(true);

            if (heroesTab != null)
                heroesTab.Refresh();
        }

        private static void UpdateTabStyle(Image background, bool selected)
        {
            if (background == null)
                return;

            background.color = selected ? new Color32(255, 197, 94, 255) : new Color32(72, 103, 126, 255);
            TMP_Text label = background.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.color = selected ? new Color32(45, 35, 24, 255) : new Color32(255, 240, 212, 255);
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }
}
