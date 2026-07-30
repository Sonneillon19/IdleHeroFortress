namespace IdleHeroFortress.DeveloperTools
{
    public readonly struct DeveloperToolResult
    {
        public bool Success { get; }
        public string Message { get; }

        private DeveloperToolResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }

        public static DeveloperToolResult Ok(string message) => new(true, message);
        public static DeveloperToolResult Fail(string message) => new(false, message);
    }
}
