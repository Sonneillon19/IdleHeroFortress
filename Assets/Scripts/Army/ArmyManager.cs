using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Heroes.Models;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Army
{
    /// <summary>Single source of truth for the ordered expedition roster.</summary>
    public sealed class ArmyManager : MonoBehaviour
    {
        public static ArmyManager Instance { get; private set; }

        private SaveData CurrentSave => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public int MaxRosterSize
        {
            get
            {
                SaveData save = CurrentSave;
                if (save == null) return ArmySaveData.DefaultMaxRosterSize;
                save.EnsureDefaults();
                return save.Army.MaxRosterSize;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RefreshFromSave("ArmyManagerStart");
        }

        internal void RefreshFromSave(string reason)
        {
            EnsureArmyData();
            PublishArmyChanged(reason);
        }

        public ArmyData GetActiveArmy()
        {
            SaveData save = CurrentSave;
            if (save == null)
                return ArmyData.FromSaveData(null);

            save.EnsureDefaults();
            return ArmyData.FromSaveData(save.Army);
        }

        public ArmyData GetActiveFormation() => GetActiveArmy();

        public IReadOnlyList<string> GetSelectedHeroIds()
        {
            SaveData save = CurrentSave;
            if (save == null) return System.Array.Empty<string>();
            save.EnsureDefaults();
            return save.Army.SelectedHeroIds;
        }

        public bool AddHeroToRoster(string heroId)
        {
            if (!TryGetValidSaveAndHero(heroId, out SaveData save))
                return false;

            if (save.Army.ContainsHero(heroId))
                return true;

            if (save.Army.SelectedHeroIds.Count >= save.Army.MaxRosterSize)
            {
                Debug.LogWarning($"[ArmyManager] Expedition roster is full ({save.Army.MaxRosterSize}).", this);
                return false;
            }

            save.Army.SelectedHeroIds.Add(heroId);
            PersistAndNotify("AddHeroToRoster");
            return true;
        }

        public bool RemoveHeroFromRoster(string heroId)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId)) return false;
            save.EnsureDefaults();
            if (!save.Army.SelectedHeroIds.Remove(heroId)) return false;
            PersistAndNotify("RemoveHeroFromRoster");
            return true;
        }

        public bool ToggleHeroInRoster(string heroId)
        {
            return IsHeroInActiveArmy(heroId) ? RemoveHeroFromRoster(heroId) : AddHeroToRoster(heroId);
        }

        public bool MoveHero(int fromIndex, int toIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return false;
            save.EnsureDefaults();
            var slots = save.Army.ActiveSlots.FindAll(slot => slot.HasHero);
            if (fromIndex < 0 || fromIndex >= slots.Count || toIndex < 0 || toIndex >= slots.Count)
                return false;
            string hero = slots[fromIndex].HeroId;
            int step = fromIndex < toIndex ? 1 : -1;
            for (int i = fromIndex; i != toIndex; i += step)
                slots[i].HeroId = slots[i + step].HeroId;
            slots[toIndex].HeroId = hero;
            save.Army.UpdateRosterFromSlots();
            PersistAndNotify("ReorderRoster");
            return true;
        }

        // Backwards-compatible APIs used by the existing Barracks UI.
        public bool AssignHeroToSlot(string heroId, int slotIndex)
        {
            return ReplaceHeroInSlot(heroId, slotIndex);
        }

        public bool AssignHeroToFirstEmptySlot(string heroId) => AddHeroToRoster(heroId);

        public bool ReplaceHeroInSlot(string heroId, int slotIndex)
        {
            if (!TryGetValidSaveAndHero(heroId, out SaveData save)) return false;
            var destination = save.Army.GetSlot(slotIndex);
            if (destination == null || destination.Locked) return false;
            var previous = save.Army.ActiveSlots.Find(slot => slot.HeroId == heroId);
            if (previous == destination) return true;
            if (previous != null) return SwapSlots(previous.SlotIndex, slotIndex);

            destination.HeroId = heroId;
            save.Army.UpdateRosterFromSlots();
            PersistAndNotify("AssignHeroToSlot");
            return true;
        }

        public bool RemoveHeroFromSlot(int slotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return false;
            save.EnsureDefaults();
            var slot = save.Army.GetSlot(slotIndex);
            if (slot == null || slot.Locked || !slot.HasHero) return false;
            slot.HeroId = string.Empty;
            save.Army.UpdateRosterFromSlots();
            PersistAndNotify("RemoveHeroFromSlot");
            return true;
        }

        public bool SwapSlots(int firstSlotIndex, int secondSlotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return false;
            save.EnsureDefaults();
            var first = save.Army.GetSlot(firstSlotIndex);
            var second = save.Army.GetSlot(secondSlotIndex);
            if (first == null || second == null || first.Locked || second.Locked ||
                first == second || (!first.HasHero && !second.HasHero))
                return false;
            (first.HeroId, second.HeroId) = (second.HeroId, first.HeroId);
            save.Army.UpdateRosterFromSlots();
            PersistAndNotify("SwapSlots");
            return true;
        }

        public string GetHeroInSlot(int slotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return string.Empty;
            save.EnsureDefaults();
            return save.Army.GetSlot(slotIndex)?.HeroId ?? string.Empty;
        }

        public int GetFirstEmptySlotIndex()
        {
            SaveData save = CurrentSave;
            if (save == null) return -1;
            save.EnsureDefaults();
            return save.Army.ActiveSlots.Find(slot => !slot.HasHero && !slot.Locked)?.SlotIndex ?? -1;
        }

        public bool IsHeroInActiveArmy(string heroId)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId)) return false;
            save.EnsureDefaults();
            return save.Army.ContainsHero(heroId);
        }

        public HeroState GetHeroState(string heroId)
        {
            SaveData save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId)) return null;
            save.EnsureDefaults();
            HeroProgressData progress = save.GetOrCreateHeroProgress(heroId);
            return HeroState.FromSaveData(progress, IsHeroUnlocked(save, heroId), IsHeroInActiveArmy(heroId));
        }

        private bool TryGetValidSaveAndHero(string heroId, out SaveData save)
        {
            save = CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(heroId)) return false;
            save.EnsureDefaults();
            if (IsHeroUnlocked(save, heroId)) return true;
            Debug.LogWarning($"[ArmyManager] Hero is not unlocked: {heroId}", this);
            return false;
        }

        private void EnsureArmyData()
        {
            SaveData save = CurrentSave;
            save?.EnsureDefaults();
        }

        private static bool IsHeroUnlocked(SaveData save, string heroId)
        {
            return save != null && save.UnlockedHeroes != null && save.UnlockedHeroes.Contains(heroId);
        }

        private void PersistAndNotify(string reason)
        {
            SaveData save = CurrentSave;
            if (save == null) return;
            save.Army.RebuildCompatibilitySlots();
            SaveManager.Instance?.TrySave();
            PublishArmyChanged(reason);
        }

        private void PublishArmyChanged(string reason)
        {
            EventBus.Publish(new ArmyChangedEvent(GetActiveArmy(), reason));
        }
    }
}
