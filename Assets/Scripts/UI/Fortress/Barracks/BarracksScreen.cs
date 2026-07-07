using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;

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
        [SerializeField] private TMP_Text descriptionText;

        [Header("Tabs")]
        [SerializeField] private GameObject armyTabRoot;
        [SerializeField] private GameObject heroesTabRoot;
        [SerializeField] private bool openArmyTabByDefault = true;

        [Header("Tab Controllers")]
        [SerializeField] private BarracksArmyTabUI armyTab;
        [SerializeField] private BarracksHeroesTabUI heroesTab;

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
                titleText.text = "Barracks";

            if (descriptionText != null)
                descriptionText.text = "Manage your active army and hero collection.";
        }

        public void ShowArmyTab()
        {
            if (armyTabRoot != null)
                armyTabRoot.SetActive(true);

            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(false);

            if (armyTab != null)
                armyTab.Refresh();
        }

        public void ShowHeroesTab()
        {
            if (armyTabRoot != null)
                armyTabRoot.SetActive(false);

            if (heroesTabRoot != null)
                heroesTabRoot.SetActive(true);

            if (heroesTab != null)
                heroesTab.Refresh();
        }
    }
}
