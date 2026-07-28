using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge.Recipes
{
    [CreateAssetMenu(fileName = "ForgeRecipeDatabase", menuName = "Idle Hero Fortress/Equipment/Forge/Recipe Database")]
    public sealed class ForgeRecipeDatabase : ScriptableObject
    {
        [SerializeField] private List<ForgeRecipeDefinition> recipes = new();
        public IReadOnlyList<ForgeRecipeDefinition> Recipes => recipes;

        public ForgeRecipeDefinition GetById(string recipeId)
        {
            if (string.IsNullOrWhiteSpace(recipeId)) return null;
            foreach (ForgeRecipeDefinition recipe in recipes)
                if (recipe != null && recipe.RecipeId == recipeId) return recipe;
            return null;
        }

        private void OnValidate()
        {
            recipes ??= new List<ForgeRecipeDefinition>();
            HashSet<string> ids = new();
            foreach (ForgeRecipeDefinition recipe in recipes)
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.RecipeId)) continue;
                if (!ids.Add(recipe.RecipeId))
                    Debug.LogError($"[ForgeRecipeDatabase] Duplicate RecipeId: {recipe.RecipeId}", this);
            }
        }
    }
}
