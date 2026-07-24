using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Loot;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EquipmentLootInstanceGrantedEvent
    {
        public LootContext Context { get; }
        public LootResult LootResult { get; }
        public EquipmentDefinition Definition { get; }
        public EquipmentInstance Instance { get; }

        public EquipmentLootInstanceGrantedEvent(
            LootContext context,
            LootResult lootResult,
            EquipmentDefinition definition,
            EquipmentInstance instance)
        {
            Context = context;
            LootResult = lootResult;
            Definition = definition;
            Instance = instance;
        }
    }
}
