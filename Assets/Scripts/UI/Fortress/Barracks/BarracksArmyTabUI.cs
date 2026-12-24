using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    public sealed class BarracksArmyTabUI : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private BarracksController barracksController;
        [SerializeField] private HeroDatabase heroDatabase;

        [Header("Army Slots")]
        [SerializeField] private Transform slotParent;
        [SerializeField] private BarracksArmySlotUI slotPrefab;

        [Header("Actions")]
        [SerializeField] private Button assignSelectedHeroButton;
        [SerializeField] private Button removeSelectedSlotButton;

        [Header("Labels")]
        [SerializeField] private TMP_Text selectedSlotText;
        [SerializeField] private TMP_Text teamSummaryText;

        private void Awake()
        {
            if (assignSelectedHeroButton != null)
                assignSelectedHeroButton.onClick.AddListener(AssignSelectedHero);

            if (removeSelectedSlotButton != null)
                removeSelectedSlotButton.onClick.AddListener(RemoveSelectedSlot);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);

            if (barracksController != null)
                barracksController.SelectedSlotChanged += HandleSelectedSlotChanged;

            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);

            if (barracksController != null)
                barracksController.SelectedSlotChanged -= HandleSelectedSlotChanged;
        }

        private void OnDestroy()
        {
            if (assignSelectedHeroButton != null)
                assignSelectedHeroButton.onClick.RemoveListener(AssignSelectedHero);

            if (removeSelectedSlotButton != null)
                removeSelectedSlotButton.onClick.RemoveListener(RemoveSelectedSlot);
        }

        public void Refresh()
        {
            BuildSlots();
            RefreshLabels();
        }

        private void BuildSlots()
        {
            if (slotParent == null || slotPrefab == null)
                return;

            for (int i = slotParent.childCount - 1; i >= 0; i--)
                Destroy(slotParent.GetChild(i).gameObject);

            ArmyData armyData = ArmyManager.Instance != null
                ? ArmyManager.Instance.GetActiveArmy()
                : null;

            if (armyData == null)
                return;

            foreach (ArmySlot slot in armyData.Slots)
            {
                if (slot == null)
                    continue;

                HeroDefinition definition = !string.IsNullOrWhiteSpace(slot.HeroId) && heroDatabase != null
                    ? heroDatabase.GetHeroById(slot.HeroId)
                    : null;

                BarracksArmySlotUI slotUI = Instantiate(slotPrefab, slotParent);
                slotUI.Initialize(
                    slot,
                    definition,
                    barracksController != null && barracksController.SelectedSlotIndex == slot.SlotIndex,
                    SelectSlot,
                    RemoveSlot);
            }
        }

        private void RefreshLabels()
        {
            int selectedSlotIndex = barracksController != null
                ? barracksController.SelectedSlotIndex
                : 0;

            if (selectedSlotText != null)
                selectedSlotText.text = $"Selected Slot: {selectedSlotIndex + 1}";

            if (teamSummaryText != null)
            {
                int filled = 0;
                int total = 0;

                ArmyData armyData = ArmyManager.Instance != null
                    ? ArmyManager.Instance.GetActiveArmy()
                    : null;

                if (armyData != null)
                {
                    foreach (ArmySlot slot in armyData.Slots)
                    {
                        if (slot == null)
                            continue;

                        total++;
                        if (!string.IsNullOrWhiteSpace(slot.HeroId))
                            filled++;
                    }
                }

                int power = CombatPowerCalculator.CalculateArmyPower(armyData, heroDatabase);
                teamSummaryText.text = $"Ejército: {filled}/{total} · Poder: {power:N0}";
            }
        }

        private void SelectSlot(int slotIndex)
        {
            if (barracksController == null)
                return;

            barracksController.SelectSlot(slotIndex);
            Refresh();
        }

        private void RemoveSlot(int slotIndex)
        {
            if (ArmyManager.Instance == null)
                return;

            ArmyManager.Instance.RemoveHeroFromSlot(slotIndex);
        }

        private void AssignSelectedHero()
        {
            if (barracksController == null)
                return;

            barracksController.AssignSelectedHeroToSelectedSlot();
        }

        private void RemoveSelectedSlot()
        {
            if (barracksController == null)
                return;

            barracksController.RemoveHeroFromSelectedSlot();
        }

        private void HandleArmyChanged(ArmyChangedEvent evt)
        {
            Refresh();
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent _) => RefreshLabels();

        private void HandleSelectedSlotChanged(int slotIndex)
        {
            Refresh();
        }
    }
}
