using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Managers;
using IdleHeroFortress.UI.Formatting;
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
        [SerializeField] private BarracksScreen barracks;

        [Header("Army Slots")]
        [SerializeField] private Transform slotParent;
        [SerializeField] private BarracksArmySlotUI slotPrefab;

        [Header("Actions")]
        [SerializeField] private Button assignSelectedHeroButton;
        [SerializeField] private Button removeSelectedSlotButton;

        [Header("Labels")]
        [SerializeField] private TMP_Text selectedSlotText;
        [SerializeField] private TMP_Text teamSummaryText;
        [SerializeField] private TMP_Text assignLabel;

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
            EventBus.Subscribe<HeroStateChangedEvent>(HandleHeroReward);

            if (barracksController != null)
                barracksController.SelectedSlotChanged += HandleSelectedSlotChanged;

            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleHeroLevelChanged);
            EventBus.Unsubscribe<HeroStateChangedEvent>(HandleHeroReward);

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
            {
                GameObject previous = slotParent.GetChild(i).gameObject;
                previous.SetActive(false);
                Destroy(previous);
            }

            ArmyData armyData = ArmyManager.Instance != null
                ? ArmyManager.Instance.GetActiveArmy()
                : null;

            if (armyData == null)
                return;

            int firstEmpty = ArmyManager.Instance.GetFirstEmptySlotIndex();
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
                    RemoveSlot,
                    slot.HasHero || slot.SlotIndex == firstEmpty);
            }
        }

        private void RefreshLabels()
        {
            int selectedSlotIndex = barracksController != null
                ? barracksController.SelectedSlotIndex
                : 0;

            ArmyData armyData = ArmyManager.Instance?.GetActiveArmy();
            ArmySlot selected = armyData?.GetSlot(selectedSlotIndex);
            bool occupied = selected?.HasHero == true;
            HeroDefinition hero = occupied ? heroDatabase?.GetHeroById(selected.HeroId) : null;
            bool available = selected != null && !selected.Locked &&
                (occupied || selectedSlotIndex == ArmyManager.Instance.GetFirstEmptySlotIndex());
            if (assignSelectedHeroButton != null) assignSelectedHeroButton.interactable = available;
            if (removeSelectedSlotButton != null) removeSelectedSlotButton.interactable = occupied && available;
            if (assignLabel != null) assignLabel.text = occupied ? "Cambiar" : "Añadir";
            if (selectedSlotText != null)
            {
                if (hero == null)
                    selectedSlotText.text = $"Puesto {selectedSlotIndex + 1}\nLibre";
                else
                {
                    int level = SaveManager.Instance?.CurrentSave?.GetOrCreateHeroProgress(hero.HeroId)?.Level ?? 1;
                    selectedSlotText.text = $"{hero.HeroName}\nNv. {level}";
                }
            }

            if (teamSummaryText != null)
            {
                int filled = 0;
                int total = 0;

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
                teamSummaryText.text = $"{filled}/{total}   ·   Poder {ResourceAmountFormatter.FormatAmount(power)}";
            }
        }

        private void SelectSlot(int slotIndex)
        {
            if (barracksController == null)
                return;

            barracksController.SelectSlot(slotIndex);
            if (string.IsNullOrEmpty(ArmyManager.Instance?.GetHeroInSlot(slotIndex)))
                AssignSelectedHero();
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

            barracks?.ChooseHero(barracksController.SelectedSlotIndex);
        }

        private void RemoveSelectedSlot()
        {
            if (barracksController == null)
                return;

            if (barracksController.RemoveHeroFromSelectedSlot())
                barracksController.SelectSlot(Mathf.Min(barracksController.SelectedSlotIndex,
                    ArmyManager.Instance.GetSelectedHeroIds().Count));
        }

        private void HandleArmyChanged(ArmyChangedEvent evt)
        {
            Refresh();
        }

        private void HandleHeroLevelChanged(HeroLevelChangedEvent _) => RefreshLabels();
        private void HandleHeroReward(HeroStateChangedEvent change)
        {
            if (change.Reason == HeroStateChangeReason.Reward) RefreshLabels();
        }

        private void HandleSelectedSlotChanged(int slotIndex)
        {
            Refresh();
        }
    }
}
