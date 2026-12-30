namespace IdleHeroFortress.Equipment.Forge
{
    public readonly struct ForgeOperationResult
    {
        public bool Success { get; }
        public ForgeOperationType Operation { get; }
        public ForgeFailureReason FailureReason { get; }
        public string InstanceId { get; }
        public int PreviousLevel { get; }
        public int NewLevel { get; }
        public long GoldAmount { get; }
        public int ForgeDustAmount { get; }
        public string Message { get; }

        private ForgeOperationResult(bool success, ForgeOperationType operation, ForgeFailureReason failureReason,
            string instanceId, int previousLevel, int newLevel, long goldAmount, int forgeDustAmount, string message)
        {
            Success = success;
            Operation = operation;
            FailureReason = failureReason;
            InstanceId = instanceId ?? string.Empty;
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
            GoldAmount = goldAmount;
            ForgeDustAmount = forgeDustAmount;
            Message = message ?? string.Empty;
        }

        public static ForgeOperationResult Succeeded(ForgeOperationType operation, string instanceId,
            int previousLevel, int newLevel, long goldAmount, int forgeDustAmount, string message)
        {
            return new ForgeOperationResult(true, operation, ForgeFailureReason.None, instanceId,
                previousLevel, newLevel, goldAmount, forgeDustAmount, message);
        }

        public static ForgeOperationResult Failed(ForgeOperationType operation, ForgeFailureReason reason,
            string instanceId, string message)
        {
            return new ForgeOperationResult(false, operation, reason, instanceId,
                0, 0, 0, 0, message);
        }
    }
}
