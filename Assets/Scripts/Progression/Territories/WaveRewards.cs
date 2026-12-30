using System;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;

namespace IdleHeroFortress.Progression.Territories
{
    public enum WaveRewardTheme { None, Forest, Desert }

    internal readonly struct WaveReward
    {
        internal readonly int Wave;
        internal readonly int Gems;
        internal readonly EquipmentDefinition Item;
        internal readonly int Outfit;
        internal readonly int Frame;

        internal WaveReward(int wave, int gems = 0, EquipmentDefinition item = null, int outfit = 0, int frame = 0)
        {
            Wave = wave;
            Gems = gems;
            Item = item;
            Outfit = outfit;
            Frame = frame;
        }

        internal string Label => Item != null ? Item.DisplayName :
            Outfit > 0 ? "Traje · " + WaveRewards.OutfitNames[Outfit] :
            Frame > 0 ? "Marco · " + WaveRewards.FrameNames[Frame] :
            $"{Gems:N0} gemas";
    }

    internal static class WaveRewards
    {
        internal static readonly string[] OutfitNames = { "Explorador", "Guardia", "Guardián del bosque", "Príncipe del desierto" };
        internal static readonly string[] FrameNames = { "Sin marco", "Flor del bosque", "Cristal de arena", "Laurel real", "Sol de amatista" };

        internal static WaveReward[] For(TerritoryDefinition territory)
        {
            int theme = (int)territory.RewardTheme;
            var mission = territory.Wave100Mission;
            int firstGems = mission != null && mission.Rewards.Count == 1 && mission.Rewards[0].ResourceId == "Gems"
                ? (int)mission.Rewards[0].Amount : 50;
            return new[]
            {
                new WaveReward(100, firstGems),
                theme > 0 ? new WaveReward(250, frame: theme) : new WaveReward(250, 100),
                territory.WaveArmor != null ? new WaveReward(500, item: territory.WaveArmor) : new WaveReward(500, 150),
                new WaveReward(750, 150),
                theme > 0 ? new WaveReward(1000, outfit: 1 + theme) : new WaveReward(1000, 200),
                new WaveReward(1500, 250),
                territory.WaveWeapon != null ? new WaveReward(2000, item: territory.WaveWeapon) : new WaveReward(2000, 350),
                new WaveReward(3000, 400),
                theme > 0 ? new WaveReward(5000, frame: 2 + theme) : new WaveReward(5000, 750),
                new WaveReward(10000, 1000),
                new WaveReward(20000, 2500)
            };
        }

        private static string Key(TerritoryDefinition territory, int wave) =>
            $"wave_reward:{territory.TerritoryId}:{wave}";

        internal static bool Claimed(SaveData save, TerritoryDefinition territory, int wave) =>
            save.HasProgressFlag(Key(territory, wave)) ||
            (wave == 100 && territory.Wave100Mission != null && save.IsMissionClaimed(territory.Wave100Mission.MissionId));

        internal static bool Available(SaveData save, TerritoryDefinition territory, int wave)
        {
            var progress = save.GetTerritoryProgress(territory.TerritoryId);
            return progress != null && progress.IsUnlocked && progress.HighestWaveReached >= wave &&
                !Claimed(save, territory, wave);
        }

        internal static bool OwnsCosmetic(SaveData save, int choice, bool frame)
        {
            if (choice < (frame ? 1 : 2)) return true;
            var database = TerritoryManager.Instance?.Database;
            if (database == null) return false;
            foreach (var territory in database.Territories)
            {
                if (territory == null) continue;
                foreach (var reward in For(territory))
                    if ((frame ? reward.Frame : reward.Outfit) == choice && Claimed(save, territory, reward.Wave))
                        return true;
            }
            return false;
        }

        internal static bool TryClaim(TerritoryDefinition territory, int wave)
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save == null || territory == null || !Available(save, territory, wave)) return false;
            var reward = Array.Find(For(territory), row => row.Wave == wave);
            if (reward.Wave == 0 || reward.Gems > int.MaxValue - save.Gems) return false;

            EquipmentInstanceData piece = null;
            if (reward.Item != null)
            {
                var inventory = InventoryService.Instance;
                if (inventory == null || EquipmentService.Instance?.Database?.GetById(reward.Item.EquipmentId) != reward.Item)
                    return false;
                piece = new EquipmentFactory(inventory.RarityRuleSet).Create(reward.Item).ToSaveData();
                piece.IsLocked = true;
            }

            // Commit the entitlement and the prize together, before notifying listeners.
            var snapshot = save.CreateSnapshot();
            var key = Key(territory, wave);
            snapshot.AddProgressFlag(key);
            if (piece != null) snapshot.Equipment.Inventory.Add(piece);
            if (reward.Gems > 0) snapshot.SetResourceAmount(ResourceType.Gems, save.Gems + reward.Gems);
            if (!manager.TrySaveSnapshot(snapshot)) return false;

            save.AddProgressFlag(key);
            if (piece != null)
            {
                save.Equipment.Inventory.Add(piece);
                EventBus.Publish(new InventoryChangedEvent(piece.InstanceId, "WaveReward", save.Equipment.Inventory.Count));
            }
            if (reward.Gems > 0)
            {
                int previous = save.Gems;
                save.SetResourceAmount(ResourceType.Gems, snapshot.Gems);
                ResourceSystem.Instance?.PublishResourceChanged(ResourceType.Gems, previous, save.Gems);
            }
            return true;
        }
    }
}
