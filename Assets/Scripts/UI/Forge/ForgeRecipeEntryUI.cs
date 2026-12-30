using System;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Forge
{
    public sealed class ForgeRecipeEntryUI : MonoBehaviour
    {
        [SerializeField] private Button selectButton;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject selectedIndicator;

        private string recipeId;
        private Action<string> onSelected;

        public void Bind(ForgeRecipeDefinition recipe, bool selected, Action<string> selectedCallback)
        {
            recipeId = recipe != null ? recipe.RecipeId : string.Empty;
            onSelected = selectedCallback;
            if (iconImage != null) { iconImage.sprite = recipe?.Icon; iconImage.enabled = iconImage.sprite != null; }
            if (nameText != null)
            {
                nameText.text = recipe != null ? recipe.DisplayName : "Receta no disponible";
                nameText.color = recipe != null && recipe.IsValid
                    ? RarityPalette.Text(recipe.OverrideRarity ? recipe.ResultRarity : recipe.ResultDefinition.BaseRarity)
                    : Color.white;
            }
            if (costText != null) costText.text = recipe != null ? $"{ResourceAmountFormatter.FormatAmount(recipe.GoldCost)} oro · {ResourceAmountFormatter.FormatAmount(recipe.ForgeDustCost)} polvo" : string.Empty;
            if (selectedIndicator != null) selectedIndicator.SetActive(selected);
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleClicked);
                selectButton.onClick.AddListener(HandleClicked);
                selectButton.interactable = recipe != null && recipe.IsValid;
            }
        }

        private void HandleClicked() => onSelected?.Invoke(recipeId);
        private void OnDestroy() { if (selectButton != null) selectButton.onClick.RemoveListener(HandleClicked); }
    }
}
