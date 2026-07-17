using IdleHeroFortress.Characters;
using IdleHeroFortress.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Equipment
{
    [RequireComponent(typeof(Button))]
    public sealed class OpenSelectedHeroEquipmentButtonUI : MonoBehaviour
    {
        [SerializeField] private HeroEquipmentScreen equipmentScreen;

        private Button button;
        private HeroSelectionManager subscribedSelectionManager;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OpenEquipment);
        }

        private void OnEnable()
        {
            TryBindSelectionManager();
            RefreshInteractable();
        }

        private void Update()
        {
            if (subscribedSelectionManager != HeroSelectionManager.Instance)
            {
                TryBindSelectionManager();
                RefreshInteractable();
            }
        }

        private void OnDisable()
        {
            UnbindSelectionManager();
        }

        private void OnDestroy()
        {
            UnbindSelectionManager();

            if (button != null)
                button.onClick.RemoveListener(OpenEquipment);
        }

        public void RefreshInteractable()
        {
            if (button == null)
                button = GetComponent<Button>();

            HeroSelectionManager selection = HeroSelectionManager.Instance;
            button.interactable = equipmentScreen != null && selection != null &&
                                  (selection.SelectedHero != null || selection.SelectedHeroDefinition != null);
        }

        private void TryBindSelectionManager()
        {
            HeroSelectionManager current = HeroSelectionManager.Instance;
            if (subscribedSelectionManager == current)
                return;

            UnbindSelectionManager();
            subscribedSelectionManager = current;

            if (subscribedSelectionManager != null)
                subscribedSelectionManager.SelectionChanged += RefreshInteractable;
        }

        private void UnbindSelectionManager()
        {
            if (subscribedSelectionManager != null)
                subscribedSelectionManager.SelectionChanged -= RefreshInteractable;

            subscribedSelectionManager = null;
        }

        private void OpenEquipment()
        {
            HeroSelectionManager selection = HeroSelectionManager.Instance;
            if (selection == null || equipmentScreen == null || ScreenManager.Instance == null)
            {
                Debug.LogWarning("[OpenSelectedHeroEquipmentButtonUI] Missing selection, screen, or ScreenManager.", this);
                return;
            }

            HeroDefinition definition = selection.SelectedHero != null
                ? selection.SelectedHero.Definition
                : selection.SelectedHeroDefinition;

            if (!equipmentScreen.SetHero(definition))
            {
                Debug.LogWarning("[OpenSelectedHeroEquipmentButtonUI] Select a hero before opening Equipment.", this);
                return;
            }

            ScreenManager.Instance.OpenScreen(equipmentScreen.ScreenId);
        }
    }
}
