using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Heroes.Models;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Army
{
    /// <summary>
    /// Single source of truth for the player's active army.
    /// It owns army state changes, validation and persistence.
    /// It must not instantiate heroes, control UI or know about combat objects.
    /// </summary>
    public sealed class ArmyManager : MonoBehaviour
    {
        public static ArmyManager Instance { get; private set; }

        private SaveData CurrentSave => SaveManager.Instance != null
            ? SaveManager.Instance.CurrentSave
            : null;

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
            EnsureArmyData();
            PublishArmyChanged("ArmyManagerStart");
        }

        public ArmyData GetActiveArmy()
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
            {
                Debug.LogWarning("[ArmyManager] Save data is not ready.");
                return ArmyData.FromSaveData(null);
            }

            saveData.EnsureDefaults();
            return ArmyData.FromSaveData(saveData.Army);
        }

        /// <summary>
        /// Backwards-compatible alias for the first Sprint 14 implementation.
        /// Prefer GetActiveArmy() in new code.
        /// </summary>
        public ArmyData GetActiveFormation()
        {
            return GetActiveArmy();
        }

        public bool AssignHeroToSlot(string heroId, int slotIndex)
        {
            if (string.IsNullOrWhiteSpace(heroId))
            {
                Debug.LogWarning("[ArmyManager] Cannot assign an empty hero id.");
                return false;
            }

            SaveData saveData = CurrentSave;

            if (saveData == null)
            {
                Debug.LogWarning("[ArmyManager] Save data is not ready.");
                return false;
            }

            saveData.EnsureDefaults();

            ArmySlotSaveData targetSlot = saveData.Army.GetSlot(slotIndex);

            if (targetSlot == null)
            {
                Debug.LogWarning($"[ArmyManager] Slot index not found: {slotIndex}");
                return false;
            }

            if (targetSlot.Locked)
            {
                Debug.LogWarning($"[ArmyManager] Slot {slotIndex} is locked.");
                return false;
            }

            if (!IsHeroUnlocked(saveData, heroId))
            {
                Debug.LogWarning($"[ArmyManager] Hero is not unlocked: {heroId}");
                return false;
            }

            RemoveHeroFromCurrentSlot(heroId);
            targetSlot.HeroId = heroId;

            PersistAndNotify("AssignHeroToSlot");

            Debug.Log($"[ArmyManager] Assigned hero {heroId} to army slot {slotIndex}.");
            return true;
        }

        public bool AssignHeroToFirstEmptySlot(string heroId)
        {
            int slotIndex = GetFirstEmptySlotIndex();

            if (slotIndex < 0)
            {
                Debug.LogWarning("[ArmyManager] No empty army slot available.");
                return false;
            }

            return AssignHeroToSlot(heroId, slotIndex);
        }

        public bool RemoveHeroFromSlot(int slotIndex)
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return false;

            saveData.EnsureDefaults();

            ArmySlotSaveData targetSlot = saveData.Army.GetSlot(slotIndex);

            if (targetSlot == null)
                return false;

            if (targetSlot.Locked)
            {
                Debug.LogWarning($"[ArmyManager] Slot {slotIndex} is locked.");
                return false;
            }

            targetSlot.HeroId = string.Empty;

            PersistAndNotify("RemoveHeroFromSlot");

            Debug.Log($"[ArmyManager] Cleared army slot {slotIndex}.");
            return true;
        }

        public bool SwapSlots(int firstSlotIndex, int secondSlotIndex)
        {
            if (firstSlotIndex == secondSlotIndex)
                return true;

            SaveData saveData = CurrentSave;

            if (saveData == null)
                return false;

            saveData.EnsureDefaults();

            ArmySlotSaveData firstSlot = saveData.Army.GetSlot(firstSlotIndex);
            ArmySlotSaveData secondSlot = saveData.Army.GetSlot(secondSlotIndex);

            if (firstSlot == null || secondSlot == null)
                return false;

            if (firstSlot.Locked || secondSlot.Locked)
            {
                Debug.LogWarning("[ArmyManager] Cannot swap locked slots.");
                return false;
            }

            (firstSlot.HeroId, secondSlot.HeroId) = (secondSlot.HeroId, firstSlot.HeroId);

            PersistAndNotify("SwapSlots");
            return true;
        }

        public string GetHeroInSlot(int slotIndex)
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return string.Empty;

            saveData.EnsureDefaults();

            ArmySlotSaveData slot = saveData.Army.GetSlot(slotIndex);
            return slot != null ? slot.HeroId : string.Empty;
        }

        public HeroState GetHeroState(string heroId)
        {
            SaveData saveData = CurrentSave;

            if (saveData == null || string.IsNullOrWhiteSpace(heroId))
                return null;

            saveData.EnsureDefaults();

            HeroProgressData progress = saveData.GetOrCreateHeroProgress(heroId);
            bool isUnlocked = IsHeroUnlocked(saveData, heroId);
            bool isEquipped = IsHeroInActiveArmy(heroId);

            return HeroState.FromSaveData(progress, isUnlocked, isEquipped);
        }

        public int GetFirstEmptySlotIndex()
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return -1;

            saveData.EnsureDefaults();

            foreach (ArmySlotSaveData slot in saveData.Army.ActiveSlots)
            {
                if (slot != null && !slot.Locked && !slot.HasHero)
                    return slot.SlotIndex;
            }

            return -1;
        }

        public bool IsHeroInActiveArmy(string heroId)
        {
            if (string.IsNullOrWhiteSpace(heroId))
                return false;

            SaveData saveData = CurrentSave;

            if (saveData == null)
                return false;

            saveData.EnsureDefaults();

            foreach (ArmySlotSaveData slot in saveData.Army.ActiveSlots)
            {
                if (slot != null && slot.HeroId == heroId)
                    return true;
            }

            return false;
        }

        private void EnsureArmyData()
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return;

            saveData.EnsureDefaults();
        }

        private void RemoveHeroFromCurrentSlot(string heroId)
        {
            SaveData saveData = CurrentSave;

            if (saveData == null)
                return;

            foreach (ArmySlotSaveData slot in saveData.Army.ActiveSlots)
            {
                if (slot != null && slot.HeroId == heroId)
                    slot.HeroId = string.Empty;
            }
        }

        private static bool IsHeroUnlocked(SaveData saveData, string heroId)
        {
            if (saveData == null || string.IsNullOrWhiteSpace(heroId))
                return false;

            saveData.EnsureDefaults();

            foreach (string unlockedHeroId in saveData.UnlockedHeroes)
            {
                if (unlockedHeroId == heroId)
                    return true;
            }

            return false;
        }

        private void PersistAndNotify(string reason)
        {
            SaveManager.Instance.Save();
            PublishArmyChanged(reason);
        }

        private void PublishArmyChanged(string reason)
        {
            EventBus.Publish(new ArmyChangedEvent(GetActiveArmy(), reason));
        }
    }
}
