using System.Linq;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Progression
{
    internal readonly struct ChestReward
    {
        internal readonly HeroDefinition Hero;
        internal readonly HeroRewardKind Kind;
        internal readonly HeroRarity Rarity;
        internal readonly int Pieces;
        internal readonly EquipmentDefinition Equipment;
        internal readonly EquipmentInstanceData Item;

        internal ChestReward(HeroDefinition hero, SaveData save)
        {
            this = default;
            Hero = hero;
            Kind = hero.GrantReward(save);
            Rarity = hero.GetRarity(save);
            Pieces = save.FindHeroProgress(hero.HeroId).EvolutionPieces;
        }

        internal ChestReward(EquipmentDefinition equipment, EquipmentInstanceData item)
        {
            this = default;
            Equipment = equipment;
            Item = item;
        }
    }

    internal enum ChestType { Heroes, Equipment }

    internal static class ChestService
    {
        internal const int Price = 10;
        internal const int BatchSize = 10;

        internal static int HeroWeight(HeroRarity rarity) => rarity switch
        {
            HeroRarity.Common => 50,
            HeroRarity.Uncommon => 25,
            HeroRarity.Rare => 13,
            HeroRarity.Epic => 7,
            HeroRarity.Legendary => 4,
            HeroRarity.Prismatic => 1,
            _ => 0
        };

        internal static bool TryOpen(HeroDatabase heroes, ChestType type, int count, out ChestReward[] rewards, out string error)
        {
            rewards = null;
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            var inventory = InventoryService.Instance;
            var database = EquipmentService.Instance?.Database;
            var resources = ResourceSystem.Instance;
            error = "El cofre todavía no está disponible.";
            if (count != 1 && count != BatchSize) return false;
            if (save == null || resources == null) return false;
            if (!ForestStory.ShopUnlocked(save))
            {
                error = "Rescata a Arbolardo al superar la oleada 25 del bosque.";
                return false;
            }
            if (type == ChestType.Heroes && heroes == null) return false;
            if (type == ChestType.Equipment && (database == null || inventory == null)) return false;
            if (type != ChestType.Heroes && type != ChestType.Equipment) return false;

            int gems = save.Gems;
            int price = count * Price;
            if (gems < price)
            {
                error = "Necesitas más gemas. Consíguelas en Misiones.";
                return false;
            }

            // Draw in order so later copies see unlocks and evolutions from earlier draws.
            var candidate = save.CreateSnapshot();
            candidate.SetResourceAmount(ResourceType.Gems, gems - price);
            var batch = new ChestReward[count];
            if (type == ChestType.Heroes)
            {
                var roster = heroes.Heroes.Where(h => h != null && h.IsCollectible &&
                    ForestStory.CanDraw(save, h.HeroId) &&
                    (!h.IsStoryRecruit || save.UnlockedHeroes.Contains(h.HeroId)))
                    .GroupBy(h => h.Rarity)
                    .Select(group => (Weight: HeroWeight(group.Key), Heroes: group.ToArray()))
                    .ToArray();
                int total = roster.Sum(group => group.Weight);
                if (total == 0) return false;
                for (int i = 0; i < count; i++)
                {
                    int roll = Random.Range(0, total);
                    foreach (var group in roster)
                    {
                        roll -= group.Weight;
                        if (roll >= 0) continue;
                        var hero = group.Heroes[Random.Range(0, group.Heroes.Length)];
                        batch[i] = new ChestReward(hero, candidate);
                        break;
                    }
                }
            }
            else
            {
                var items = database.EquipmentDefinitions.Where(e => e != null && !e.ExcludeFromChests &&
                    !string.IsNullOrWhiteSpace(e.EquipmentId) && e.Slot != EquipmentSlot.None).ToArray();
                if (items.Length == 0) return false;
                var factory = new EquipmentFactory(inventory.RarityRuleSet);
                for (int i = 0; i < count; i++)
                {
                    var equipment = items[Random.Range(0, items.Length)];
                    var item = factory.Create(equipment).ToSaveData();
                    candidate.Equipment.Inventory.Add(item);
                    batch[i] = new ChestReward(equipment, item);
                }
            }

            if (candidate.ForestChapter != ForestChapter.Legacy && candidate.ForestGuide == ForestGuide.Shop)
                candidate.FirstRunTutorialPending = false;
            if (!manager.TrySaveSnapshot(candidate))
            {
                error = "No se pudo guardar el cofre. Conservas tus gemas.";
                return false;
            }

            save.SetResourceAmount(ResourceType.Gems, candidate.Gems);
            save.FirstRunTutorialPending = candidate.FirstRunTutorialPending;
            foreach (var result in batch)
            {
                if (result.Item != null)
                    save.Equipment.Inventory.Add(result.Item);
            }

            var affected = batch.Where(r => r.Hero != null).Select(r => r.Hero.HeroId).Distinct();
            foreach (string id in affected)
            {
                save.AddUnlockedHeroIfMissing(id);
                var progress = save.GetOrCreateHeroProgress(id);
                var updated = candidate.FindHeroProgress(id);
                progress.EvolutionSteps = updated.EvolutionSteps;
                progress.EvolutionPieces = updated.EvolutionPieces;
            }

            resources.PublishResourceChanged(ResourceType.Gems, gems, save.Gems);
            foreach (string id in affected)
                EventBus.Publish(new HeroStateChangedEvent(id, HeroStateChangeReason.Reward));
            foreach (var result in batch)
            {
                if (result.Item != null)
                    EventBus.Publish(new InventoryChangedEvent(result.Item.InstanceId, "Chest", save.Equipment.Inventory.Count));
            }

            rewards = batch;
            error = null;
            return true;
        }
    }
}
