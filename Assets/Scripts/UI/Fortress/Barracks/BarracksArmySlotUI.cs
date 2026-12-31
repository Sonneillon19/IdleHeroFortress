using System;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress.Barracks
{
    public sealed class BarracksArmySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Labels")]
        [SerializeField] private TMP_Text slotTitleText;
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text statusText;

        [Header("Visuals")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject selectedIndicator;

        [Header("Buttons")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Button removeButton;

        private int slotIndex;
        private string heroId;
        private Image dragPortrait;
        private RectTransform dragCanvas;
        private ScrollRect scroll;
        private int dragPointer;
        private Action<int> onSelected;
        private Action<int> onRemoveRequested;

        private void Awake()
        {
            scroll = GetComponentInParent<ScrollRect>();
            if (selectButton != null)
                selectButton.onClick.AddListener(HandleSelectClicked);

            if (removeButton != null)
                removeButton.onClick.AddListener(HandleRemoveClicked);
        }

        private void OnDestroy()
        {
            if (selectButton != null)
                selectButton.onClick.RemoveListener(HandleSelectClicked);

            if (removeButton != null)
                removeButton.onClick.RemoveListener(HandleRemoveClicked);
        }

        public void Initialize(
            ArmySlot slot,
            HeroDefinition heroDefinition,
            bool isSelected,
            Action<int> selectedCallback,
            Action<int> removeRequestedCallback,
            bool available = true)
        {
            if (slot == null)
                return;

            slotIndex = slot.SlotIndex;
            onSelected = selectedCallback;
            onRemoveRequested = removeRequestedCallback;

            if (selectButton != null)
                selectButton.interactable = available && !slot.Locked;

            if (selectedIndicator != null)
                selectedIndicator.SetActive(isSelected);

            bool hasHero = heroDefinition != null;
            heroId = hasHero && !slot.Locked ? heroDefinition.HeroId : null;
            if (slotTitleText != null)
                slotTitleText.text = slot.Locked ? "Bloqueado" : hasHero && heroDefinition.Portrait == null
                    ? heroDefinition.HeroName : !hasHero && available ? "+" : string.Empty;

            if (heroNameText != null)
            {
                heroNameText.text = hasHero ? heroDefinition.HeroName : "Empty";
                heroNameText.color = hasHero ? RarityPalette.Text(heroDefinition.CurrentRarity) : Color.white;
            }

            if (levelText != null)
                levelText.text = hasHero ? $"Lv. {GetHeroLevel(heroDefinition.HeroId)}" : "-";

            if (statusText != null)
            {
                if (slot.Locked)
                    statusText.text = "Locked";
                else
                    statusText.text = hasHero ? "Equipped" : "Available";
            }

            if (portraitImage != null)
            {
                portraitImage.sprite = hasHero ? heroDefinition.Portrait : null;
                portraitImage.color = Color.white;
                portraitImage.enabled = hasHero && heroDefinition.Portrait != null;
            }

            if (removeButton != null)
                removeButton.interactable = hasHero && !slot.Locked;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (dragPortrait != null || eventData.button != PointerEventData.InputButton.Left)
                return;
            if (heroId == null)
            {
                scroll?.OnBeginDrag(eventData);
                return;
            }
            if (removeButton != null && eventData.pointerPress == removeButton.gameObject) return;
            var canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return;
            eventData.eligibleForClick = false;
            dragPointer = eventData.pointerId;
            dragCanvas = (RectTransform)canvas.transform;
            dragPortrait = new GameObject("Héroe en movimiento", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            dragPortrait.transform.SetParent(dragCanvas, false);
            dragPortrait.raycastTarget = false;
            dragPortrait.sprite = portraitImage?.sprite;
            dragPortrait.preserveAspect = true;
            dragPortrait.color = new Color(1f, 1f, 1f, .85f);
            dragPortrait.rectTransform.sizeDelta = new Vector2(134, 134);
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (heroId == null)
            {
                scroll?.OnDrag(eventData);
                return;
            }
            if (dragPortrait == null || dragPointer != eventData.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragCanvas, eventData.position, eventData.pressEventCamera, out var point))
                dragPortrait.rectTransform.localPosition = point;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (heroId == null)
            {
                scroll?.OnEndDrag(eventData);
                return;
            }
            if (dragPortrait == null || dragPointer != eventData.pointerId) return;
            ClearDrag();
            var target = eventData.pointerCurrentRaycast.gameObject?.GetComponentInParent<BarracksArmySlotUI>();
            if (target == null || target == this || target.transform.parent != transform.parent) return;
            var army = ArmyManager.Instance;
            if (army?.GetHeroInSlot(slotIndex) == heroId)
                army.SwapSlots(slotIndex, target.slotIndex);
        }

        private void OnDisable() => ClearDrag();

        private void ClearDrag()
        {
            if (dragPortrait != null) Destroy(dragPortrait.gameObject);
            dragPortrait = null;
        }

        private int GetHeroLevel(string heroId)
        {
            SaveData saveData = SaveManager.Instance != null
                ? SaveManager.Instance.CurrentSave
                : null;

            if (saveData == null)
                return 1;

            HeroProgressData progress = saveData.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        private void HandleSelectClicked()
        {
            onSelected?.Invoke(slotIndex);
        }

        private void HandleRemoveClicked()
        {
            onRemoveRequested?.Invoke(slotIndex);
        }
    }
}
