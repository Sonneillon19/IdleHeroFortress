using IdleHeroFortress.Equipment;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Loot
{
    public sealed class LootFeedEntryUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Image rarityAccentImage;

        public string GroupKey { get; private set; }
        public int Amount { get; private set; }
        public float LastUpdatedAt { get; private set; }

        public void Bind(
            string groupKey,
            string displayName,
            int amount,
            Sprite icon,
            bool hasEquipmentRarity,
            EquipmentRarity rarity)
        {
            GroupKey = groupKey ?? string.Empty;
            Amount = Mathf.Max(1, amount);
            LastUpdatedAt = Time.unscaledTime;

            if (messageText != null)
            {
                messageText.text = Amount > 1 ? $"{displayName} x{ResourceAmountFormatter.FormatAmount(Amount)}" : displayName;
                messageText.color = hasEquipmentRarity ? RarityPalette.Text(rarity) : new Color32(255, 240, 212, 255);
            }

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
                iconImage.preserveAspect = true;
            }

            if (rarityAccentImage != null)
            {
                rarityAccentImage.gameObject.SetActive(hasEquipmentRarity);
                if (hasEquipmentRarity)
                    rarityAccentImage.color = RarityPalette.Accent(rarity);
            }
        }

        public void AddAmount(string displayName, int amount)
        {
            Amount += Mathf.Max(1, amount);
            LastUpdatedAt = Time.unscaledTime;
            if (messageText != null)
                messageText.text = $"{displayName} x{ResourceAmountFormatter.FormatAmount(Amount)}";
        }
    }
}
