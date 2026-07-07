using System;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using UnityEngine;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    /// <summary>
    /// Thin UI controller for the Barracks screen.
    /// It does not own army data; it only translates UI intent into ArmyManager calls.
    /// </summary>
    public sealed class BarracksController : MonoBehaviour
    {
        [SerializeField] private HeroSelectionManager heroSelectionManager;
        [SerializeField] private int defaultSelectedSlotIndex;

        public int SelectedSlotIndex { get; private set; }

        public event Action<int> SelectedSlotChanged;

        private void Awake()
        {
            SelectedSlotIndex = Mathf.Max(0, defaultSelectedSlotIndex);
        }

        public void SelectSlot(int slotIndex)
        {
            SelectedSlotIndex = Mathf.Max(0, slotIndex);
            SelectedSlotChanged?.Invoke(SelectedSlotIndex);
        }

        public bool AssignSelectedHeroToSelectedSlot()
        {
            HeroDefinition selectedHero = GetSelectedHeroDefinition();

            if (selectedHero == null)
            {
                Debug.LogWarning("[BarracksController] No hero definition selected.");
                return false;
            }

            return AssignHeroToSlot(selectedHero.HeroId, SelectedSlotIndex);
        }

        public bool AssignSelectedHeroToFirstEmptySlot()
        {
            HeroDefinition selectedHero = GetSelectedHeroDefinition();

            if (selectedHero == null)
            {
                Debug.LogWarning("[BarracksController] No hero definition selected.");
                return false;
            }

            if (ArmyManager.Instance == null)
            {
                Debug.LogWarning("[BarracksController] ArmyManager is missing.");
                return false;
            }

            return ArmyManager.Instance.AssignHeroToFirstEmptySlot(selectedHero.HeroId);
        }

        public bool AssignHeroToSlot(string heroId, int slotIndex)
        {
            if (ArmyManager.Instance == null)
            {
                Debug.LogWarning("[BarracksController] ArmyManager is missing.");
                return false;
            }

            return ArmyManager.Instance.AssignHeroToSlot(heroId, slotIndex);
        }

        public bool RemoveHeroFromSelectedSlot()
        {
            if (ArmyManager.Instance == null)
            {
                Debug.LogWarning("[BarracksController] ArmyManager is missing.");
                return false;
            }

            return ArmyManager.Instance.RemoveHeroFromSlot(SelectedSlotIndex);
        }

        public HeroDefinition GetSelectedHeroDefinition()
        {
            HeroSelectionManager selectionManager = heroSelectionManager != null
                ? heroSelectionManager
                : HeroSelectionManager.Instance;

            if (selectionManager == null)
                return null;

            return selectionManager.SelectedHeroDefinition != null
                ? selectionManager.SelectedHeroDefinition
                : selectionManager.SelectedHero != null
                    ? selectionManager.SelectedHero.Definition
                    : null;
        }
    }
}
