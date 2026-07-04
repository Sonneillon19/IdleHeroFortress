using IdleHeroFortress.Fortress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress
{
    /// <summary>
    /// Optional reusable read-only card for showing building information.
    /// Not required for the first setup, but useful for future details panels.
    /// </summary>
    public sealed class BuildingCardUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image iconImage;

        public void SetBuilding(BuildingDefinition definition)
        {
            if (nameText != null)
                nameText.text = definition != null ? definition.DisplayName : "Building";

            if (descriptionText != null)
                descriptionText.text = definition != null ? definition.Description : string.Empty;

            if (statusText != null)
                statusText.text = definition != null && definition.ComingSoon ? "Coming Soon" : "Available";

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }
        }

        public void Clear()
        {
            SetBuilding(null);
        }
    }
}
