using IdleHeroFortress.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    public sealed class BarracksHeroesTabUI : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private BarracksController barracksController;
        [SerializeField] private HeroCollectionPanelUI heroCollectionPanel;
        [SerializeField] private SelectedHeroPanelUI selectedHeroPanel;

        [Header("Actions")]
        [SerializeField] private Button assignToSelectedSlotButton;
        [SerializeField] private Button assignToFirstEmptySlotButton;

        [Header("Labels")]
        [SerializeField] private TMP_Text helperText;

        private void Awake()
        {
            if (assignToSelectedSlotButton != null)
                assignToSelectedSlotButton.onClick.AddListener(AssignToSelectedSlot);

            if (assignToFirstEmptySlotButton != null)
                assignToFirstEmptySlotButton.onClick.AddListener(AssignToFirstEmptySlot);
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (assignToSelectedSlotButton != null)
                assignToSelectedSlotButton.onClick.RemoveListener(AssignToSelectedSlot);

            if (assignToFirstEmptySlotButton != null)
                assignToFirstEmptySlotButton.onClick.RemoveListener(AssignToFirstEmptySlot);
        }

        public void Refresh()
        {
            if (heroCollectionPanel != null)
                heroCollectionPanel.Refresh();

            if (selectedHeroPanel != null)
                selectedHeroPanel.SendMessage("Refresh", SendMessageOptions.DontRequireReceiver);

            RefreshHelperText();
        }

        private void AssignToSelectedSlot()
        {
            if (barracksController == null)
                return;

            barracksController.AssignSelectedHeroToSelectedSlot();
            RefreshHelperText();
        }

        private void AssignToFirstEmptySlot()
        {
            if (barracksController == null)
                return;

            barracksController.AssignSelectedHeroToFirstEmptySlot();
            RefreshHelperText();
        }

        private void RefreshHelperText()
        {
            if (helperText == null)
                return;

            int slotIndex = barracksController != null
                ? barracksController.SelectedSlotIndex + 1
                : 1;

            helperText.text = $"Select a hero, then assign it to Slot {slotIndex} or to the first empty slot.";
        }
    }
}
