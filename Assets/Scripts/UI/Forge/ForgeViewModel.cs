using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Save;
using IdleHeroFortress.Equipment.Services;

namespace IdleHeroFortress.UI.Forge
{
    /// <summary>Lightweight presentation state for the Forge screen.</summary>
    public sealed class ForgeViewModel
    {
        public ForgeOperationType ActiveOperation { get; private set; } = ForgeOperationType.Upgrade;
        public string SelectedInstanceId { get; private set; } = string.Empty;
        public string SelectedRecipeId { get; private set; } = string.Empty;
        public int SelectedAffixIndex { get; private set; } = -1;

        public void SelectOperation(ForgeOperationType operation) => ActiveOperation = operation;
        public void SelectItem(string instanceId) { SelectedInstanceId = instanceId ?? string.Empty; SelectedAffixIndex = -1; }
        public void SelectRecipe(string recipeId) => SelectedRecipeId = recipeId ?? string.Empty;
        public void SelectAffix(int index) => SelectedAffixIndex = index;
        public void ClearItem() { SelectedInstanceId = string.Empty; SelectedAffixIndex = -1; }

        public EquipmentInstanceData GetSelectedItem() =>
            InventoryService.Instance?.GetItem(SelectedInstanceId);

        public ForgeRecipeDefinition GetSelectedRecipe() =>
            ForgeSystem.Instance?.RecipeDatabase?.GetById(SelectedRecipeId);
    }
}
