using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    /// <summary>
    /// First fortress building screen.
    ///
    /// This is intentionally a light placeholder for Sprint 14.7.
    /// The real Army/Barracks UI will be connected in the next sprint.
    /// </summary>
    public sealed class BarracksScreen : UIScreen
    {
        [Header("Temporary UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;

        protected override void OnRefresh()
        {
            if (titleText != null)
                titleText.text = "Barracks";

            if (descriptionText != null)
                descriptionText.text = "Army Management foundation ready. Active Army UI will be connected in the next phase.";
        }
    }
}
