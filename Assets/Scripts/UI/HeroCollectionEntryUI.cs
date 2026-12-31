using System;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class HeroCollectionEntryUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("UI")]
        [SerializeField] private TMP_Text heroNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private TMP_Text upgradeButtonText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Button selectButton;
        [SerializeField] private Button upgradeButton;

        [Header("Expedition Roster (Optional)")]
        [SerializeField] private Button rosterButton;
        [SerializeField] private TMP_Text rosterButtonText;
        [SerializeField] private GameObject rosterSelectedIndicator;

        private HeroDefinition heroDefinition;
        internal Button RosterButton => rosterButton;
        internal Button UpgradeButton => upgradeButton;
        internal RectTransform EquipmentButton => selectButton?.transform as RectTransform;
        internal string HeroId => heroDefinition?.HeroId;
        private Action<HeroDefinition> onSelected;
        private Action<HeroDefinition> onUpgradeRequested;
        private Action<HeroDefinition> onRosterToggleRequested;
        private Action<HeroDefinition> onEquipment;
        private long upgradeCost;

        private void OnEnable() => EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
        private void OnDisable() => EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);

        private void OnGoldChanged(GoldChangedEvent change)
        {
            if (upgradeButton != null)
                upgradeButton.interactable = onUpgradeRequested != null && upgradeCost > 0 && upgradeCost <= change.NewGold;
        }

        private void Awake()
        {
            selectButton?.onClick.AddListener(HandleSelectClick);
            upgradeButton?.onClick.AddListener(HandleUpgradeClick);
            rosterButton?.onClick.AddListener(HandleRosterClick);
        }

        private void OnDestroy()
        {
            selectButton?.onClick.RemoveListener(HandleSelectClick);
            upgradeButton?.onClick.RemoveListener(HandleUpgradeClick);
            rosterButton?.onClick.RemoveListener(HandleRosterClick);
        }

        public void Initialize(HeroDefinition definition, int level, Action<HeroDefinition> selectedCallback)
            => Initialize(definition, level, selectedCallback, null, null, false, true);

        public void Initialize(HeroDefinition definition, int level,
            Action<HeroDefinition> selectedCallback, Action<HeroDefinition> upgradeCallback)
            => Initialize(definition, level, selectedCallback, upgradeCallback, null, false, true);

        public void Initialize(
            HeroDefinition definition,
            int level,
            Action<HeroDefinition> selectedCallback,
            Action<HeroDefinition> upgradeCallback,
            Action<HeroDefinition> rosterToggleCallback,
            bool isInRoster,
            bool canAddToRoster,
            Action<HeroDefinition> equipmentCallback = null,
            bool choosingSlot = false,
            bool replacing = false)
        {
            heroDefinition = definition;
            onSelected = selectedCallback;
            onUpgradeRequested = upgradeCallback;
            onRosterToggleRequested = rosterToggleCallback;
            onEquipment = equipmentCallback;

            if (heroNameText != null)
            {
                heroNameText.text = definition != null ? definition.HeroName : "Unknown Hero";
                heroNameText.color = definition != null ? RarityPalette.Text(definition.CurrentRarity) : Color.white;
            }
            if (levelText != null)
            {
                levelText.text = $"Nv. {Mathf.Max(1, level)}";
                if (definition != null)
                {
                    var rarity = definition.CurrentRarity;
                    var progress = IdleHeroFortress.Managers.SaveManager.Instance?.CurrentSave?.FindHeroProgress(definition.HeroId);
                    levelText.text += $" · {RarityPalette.HeroLabel(rarity)}";
                    if (rarity != HeroRarity.Prismatic)
                        levelText.text += $" · {progress?.EvolutionPieces ?? 0}/{HeroDefinition.PiecesPerEvolution}";
                }
            }
            if (powerText != null)
                powerText.text = $"Poder {ResourceAmountFormatter.FormatAmount(CombatPowerCalculator.CalculateHeroPower(definition, level))}";
            int count = HeroRuntimeStatsCalculator.GetBatchCount(definition, level, UpgradeBatch.Quantity);
            upgradeCost = HeroRuntimeStatsCalculator.GetBatchCost(definition, level, count);
            if (upgradeButtonText != null)
                upgradeButtonText.text = count == 0 ? "Nivel máximo" : $"Mejorar x{count}\n<size=85%>{ResourceAmountFormatter.FormatAmount(upgradeCost)} oro</size>";
            if (upgradeButton != null)
                upgradeButton.interactable = upgradeCallback != null && upgradeCost > 0 && upgradeCost <= (GoldSystem.Instance?.GetCurrentGold() ?? 0);
            if (portraitImage != null)
            {
                portraitImage.sprite = definition != null ? definition.Portrait : null;
                portraitImage.color = Color.white;
                portraitImage.enabled = portraitImage.sprite != null;
            }

            if (rosterSelectedIndicator != null) rosterSelectedIndicator.SetActive(isInRoster);
            if (rosterButtonText != null)
                rosterButtonText.text = choosingSlot ? "Elegir" : isInRoster ? "Retirar" : "Añadir";
            if (rosterButton != null)
            {
                rosterButton.gameObject.SetActive(rosterToggleCallback != null);
                rosterButton.interactable = choosingSlot ? !isInRoster || replacing : isInRoster || canAddToRoster;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;

            if (selectButton == null || !selectButton.interactable || heroDefinition == null)
                return;

            onSelected?.Invoke(heroDefinition);
        }

        private void HandleSelectClick()
        {
            if (heroDefinition != null)
                (onEquipment ?? onSelected)?.Invoke(heroDefinition);
        }

        private void HandleUpgradeClick()
        {
            if (heroDefinition != null)
                onUpgradeRequested?.Invoke(heroDefinition);
        }

        private void HandleRosterClick()
        {
            if (heroDefinition != null)
                onRosterToggleRequested?.Invoke(heroDefinition);
        }
    }
}
