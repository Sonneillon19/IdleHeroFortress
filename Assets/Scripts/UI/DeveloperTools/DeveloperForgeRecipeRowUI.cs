using System;
using IdleHeroFortress.Equipment.Forge.Recipes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperForgeRecipeRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button craftButton;
        private ForgeRecipeDefinition recipe;
        private Action<string> callback;

        public void Bind(ForgeRecipeDefinition forgeRecipe, Action<string> craftCallback)
        {
            recipe = forgeRecipe;
            callback = craftCallback;
            if (summaryText != null)
                summaryText.text = recipe == null ? "Missing recipe" : $"{recipe.DisplayName}\n{recipe.GoldCost:N0} Gold · {recipe.ForgeDustCost:N0} Dust";
            craftButton?.onClick.RemoveAllListeners();
            craftButton?.onClick.AddListener(() => callback?.Invoke(recipe?.RecipeId));
        }
    }
}
