using System;
using IdleHeroFortress.Fortress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress
{
    public sealed class BuildingButtonUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button button;

        [Header("Status Labels")]
        [SerializeField] private string comingSoonLabel = "Coming Soon";
        [SerializeField] private string openLabel = "Open";

        private BuildingDefinition definition;
        private Action<BuildingDefinition> onClicked;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void Initialize(BuildingDefinition buildingDefinition, Action<BuildingDefinition> clickCallback)
        {
            definition = buildingDefinition;
            onClicked = clickCallback;

            if (nameText != null)
                nameText.text = definition != null ? definition.DisplayName : "Unknown";

            if (descriptionText != null)
                descriptionText.text = definition != null ? definition.Description : string.Empty;

            if (statusText != null)
                statusText.text = GetStatusText(definition);

            if (iconImage != null)
            {
                iconImage.sprite = definition != null ? definition.Icon : null;
                iconImage.enabled = iconImage.sprite != null;

                if (nameText != null)
                {
                    RectTransform label = nameText.rectTransform;
                    Vector2 upperInset = label.offsetMax;
                    upperInset.y = iconImage.enabled ? -105f : -8f;
                    label.offsetMax = upperInset;
                }
            }

            if (button != null)
                button.interactable = definition != null;
        }

        private string GetStatusText(BuildingDefinition building)
        {
            if (building == null)
                return string.Empty;

            return building.ComingSoon ? comingSoonLabel : openLabel;
        }

        private void HandleClick()
        {
            if (definition == null)
                return;

            onClicked?.Invoke(definition);
        }
    }
}
