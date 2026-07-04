using IdleHeroFortress.Fortress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress
{
    public sealed class PlaceholderBuildingPanelUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image iconImage;

        public void Show(BuildingDefinition definition)
        {
            gameObject.SetActive(true);

            if (titleText != null)
                titleText.text = definition != null ? definition.DisplayName : "Building";

            if (descriptionText != null)
                descriptionText.text = definition != null ? definition.Description : string.Empty;

            if (statusText != null)
            {
                if (definition == null)
                    statusText.text = string.Empty;
                else if (definition.ComingSoon)
                    statusText.text = "This building is prepared for future development.";
                else
                    statusText.text = "This building is available but no screen is registered yet.";
            }

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
