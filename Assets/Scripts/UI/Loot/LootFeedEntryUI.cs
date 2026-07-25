using IdleHeroFortress.Equipment;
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
                messageText.text = Amount > 1 ? $"{displayName} x{Amount}" : displayName;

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
                    rarityAccentImage.color = GetRarityColor(rarity);
            }
        }

        public void AddAmount(string displayName, int amount)
        {
            Amount += Mathf.Max(1, amount);
            LastUpdatedAt = Time.unscaledTime;
            if (messageText != null)
                messageText.text = $"{displayName} x{Amount}";
        }

        private static Color GetRarityColor(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Uncommon => new Color32(74, 201, 98, 255),
            EquipmentRarity.Rare => new Color32(74, 144, 226, 255),
            EquipmentRarity.Epic => new Color32(174, 92, 230, 255),
            EquipmentRarity.Legendary => new Color32(236, 164, 55, 255),
            EquipmentRarity.Mythic => new Color32(224, 72, 72, 255),
            _ => new Color32(220, 220, 220, 255)
        };
    }
}
