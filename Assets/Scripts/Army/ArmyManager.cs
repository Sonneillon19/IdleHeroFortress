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
            List<string> roster = save.Army.SelectedHeroIds;
            if (fromIndex < 0 || fromIndex >= roster.Count || toIndex < 0 || toIndex >= roster.Count)
                return false;
            string hero = roster[fromIndex];
            roster.RemoveAt(fromIndex);
            roster.Insert(toIndex, hero);
            PersistAndNotify("ReorderRoster");
            return true;
        }

        // Backwards-compatible APIs used by the existing Barracks UI.
        public bool AssignHeroToSlot(string heroId, int slotIndex)
        {
            if (!TryGetValidSaveAndHero(heroId, out SaveData save)) return false;
            List<string> roster = save.Army.SelectedHeroIds;
            roster.Remove(heroId);
            int insertIndex = Mathf.Clamp(slotIndex, 0, Mathf.Min(roster.Count, save.Army.MaxRosterSize - 1));
            if (roster.Count >= save.Army.MaxRosterSize) roster.RemoveAt(roster.Count - 1);
            roster.Insert(insertIndex, heroId);
            PersistAndNotify("AssignHeroToSlot");
            return true;
        }

        public bool AssignHeroToFirstEmptySlot(string heroId) => AddHeroToRoster(heroId);

        public bool ReplaceHeroInSlot(string heroId, int slotIndex)
        {
            if (!TryGetValidSaveAndHero(heroId, out SaveData save)) return false;
            List<string> roster = save.Army.SelectedHeroIds;
            if (slotIndex < 0 || slotIndex >= roster.Count) return false;

            int previousIndex = roster.IndexOf(heroId);
            if (previousIndex == slotIndex) return true;
            if (previousIndex >= 0) return SwapSlots(previousIndex, slotIndex);

            roster[slotIndex] = heroId;
            PersistAndNotify("AssignHeroToSlot");
            return true;
        }

        public bool RemoveHeroFromSlot(int slotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return false;
            save.EnsureDefaults();
            if (slotIndex < 0 || slotIndex >= save.Army.SelectedHeroIds.Count) return false;
            save.Army.SelectedHeroIds.RemoveAt(slotIndex);
            PersistAndNotify("RemoveHeroFromSlot");
            return true;
        }

        public bool SwapSlots(int firstSlotIndex, int secondSlotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return false;
            save.EnsureDefaults();
            List<string> roster = save.Army.SelectedHeroIds;
            if (firstSlotIndex < 0 || secondSlotIndex < 0 || firstSlotIndex >= roster.Count || secondSlotIndex >= roster.Count)
                return false;
            (roster[firstSlotIndex], roster[secondSlotIndex]) = (roster[secondSlotIndex], roster[firstSlotIndex]);
            PersistAndNotify("SwapSlots");
            return true;
        }

        public string GetHeroInSlot(int slotIndex)
        {
            SaveData save = CurrentSave;
            if (save == null) return string.Empty;
            save.EnsureDefaults();
            return slotIndex >= 0 && slotIndex < save.Army.SelectedHeroIds.Count
                ? save.Army.SelectedHeroIds[slotIndex]
                : string.Empty;
        }

        public int GetFirstEmptySlotIndex()
        {
            SaveData save = CurrentSave;
            if (save == null) return -1;
            save.EnsureDefaults();
            return save.Army.SelectedHeroIds.Count < save.Army.MaxRosterSize
                ? save.Army.SelectedHeroIds.Count
                : -1;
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
