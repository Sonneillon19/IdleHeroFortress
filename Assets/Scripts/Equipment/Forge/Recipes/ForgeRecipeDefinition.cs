using IdleHeroFortress.Equipment.Rarity;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Forge.Recipes
{
    [CreateAssetMenu(fileName = "ForgeRecipe", menuName = "Idle Hero Fortress/Equipment/Forge/Recipe")]
    public sealed class ForgeRecipeDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string recipeId;
        [SerializeField] private string displayName;
        [TextArea, SerializeField] private string description;

        [Header("Result")]
        [SerializeField] private EquipmentDefinition resultDefinition;
        [SerializeField] private bool overrideRarity;
        [SerializeField] private EquipmentRarity resultRarity = EquipmentRarity.Common;
        [Min(1), SerializeField] private int resultLevel = 1;

        [Header("Cost")]
        [Min(0), SerializeField] private int goldCost = 300;
        [Min(0), SerializeField] private int forgeDustCost = 20;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;

        public string RecipeId => recipeId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) && resultDefinition != null ? resultDefinition.DisplayName : displayName;
        public string Description => description;
        public EquipmentDefinition ResultDefinition => resultDefinition;
        public bool OverrideRarity => overrideRarity;
        public EquipmentRarity ResultRarity => resultRarity;
        public int ResultLevel => Mathf.Max(1, resultLevel);
        public int GoldCost => Mathf.Max(0, goldCost);
        public int ForgeDustCost => Mathf.Max(0, forgeDustCost);
        public Sprite Icon => icon != null ? icon : resultDefinition != null ? resultDefinition.Icon : null;
        public bool IsValid => !string.IsNullOrWhiteSpace(recipeId) && resultDefinition != null;

        private void OnValidate()
        {
            recipeId = recipeId?.Trim();
            displayName = displayName?.Trim();
            resultLevel = Mathf.Max(1, resultLevel);
            goldCost = Mathf.Max(0, goldCost);
            forgeDustCost = Mathf.Max(0, forgeDustCost);
        }
    }
}
