using IdleHeroFortress.Economy.Resources;

namespace IdleHeroFortress.Loot
{
    public sealed class ResourceLootGrantHandler : ILootGrantHandler
    {
        public bool CanHandle(LootDefinition definition)
        {
            return definition != null && definition.LootType == LootType.Resource;
        }

        public LootGrantResult Grant(LootResult result, LootContext context)
        {
            if (result == null || !result.IsValid)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.InvalidResult,
                    "The resource loot result is invalid.");
            }

            if (ResourceSystem.Instance == null)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.MissingDependency,
                    "ResourceSystem.Instance is not available.");
            }

            ResourceSystem.Instance.Add(result.Definition.ResourceType, result.Amount);
            return LootGrantResult.Success(result, result.Amount);
        }
    }
}
