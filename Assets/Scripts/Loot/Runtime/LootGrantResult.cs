using System;

namespace IdleHeroFortress.Loot
{
    public sealed class LootGrantResult
    {
        public LootResult LootResult { get; }
        public LootGrantStatus Status { get; }
        public int GrantedAmount { get; }
        public string Message { get; }

        public bool IsSuccess => Status == LootGrantStatus.Success;
        public bool IsPartialSuccess => Status == LootGrantStatus.PartialSuccess;
        public bool HasGrantedAnything => GrantedAmount > 0;

        public LootGrantResult(
            LootResult lootResult,
            LootGrantStatus status,
            int grantedAmount,
            string message = null)
        {
            LootResult = lootResult;
            Status = status;
            GrantedAmount = Math.Max(0, grantedAmount);
            Message = message ?? string.Empty;
        }

        public static LootGrantResult Success(LootResult result, int grantedAmount, string message = null)
        {
            return new LootGrantResult(result, LootGrantStatus.Success, grantedAmount, message);
        }

        public static LootGrantResult Failure(
            LootResult result,
            LootGrantStatus status,
            string message)
        {
            return new LootGrantResult(result, status, 0, message);
        }

        public override string ToString()
        {
            string lootName = LootResult?.Definition != null
                ? LootResult.Definition.DisplayName
                : "Unknown Loot";

            return $"{lootName}: {Status}, granted {GrantedAmount}. {Message}".Trim();
        }
    }
}
