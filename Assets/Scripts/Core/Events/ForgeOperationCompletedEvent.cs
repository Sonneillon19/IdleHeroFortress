using IdleHeroFortress.Equipment.Forge;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct ForgeOperationCompletedEvent
    {
        public ForgeOperationResult Result { get; }

        public ForgeOperationCompletedEvent(ForgeOperationResult result)
        {
            Result = result;
        }
    }
}
