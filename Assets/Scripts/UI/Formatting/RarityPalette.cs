using IdleHeroFortress.Characters;
using IdleHeroFortress.Equipment;
using UnityEngine;

namespace IdleHeroFortress.UI.Formatting
{
    internal static class RarityPalette
    {
        public static Color Accent(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Uncommon => new Color32(74, 201, 98, 255),
            EquipmentRarity.Rare => new Color32(74, 144, 226, 255),
            EquipmentRarity.Epic => new Color32(174, 92, 230, 255),
            EquipmentRarity.Legendary => new Color32(236, 164, 55, 255),
            EquipmentRarity.Mythic => new Color32(224, 72, 72, 255),
            _ => new Color32(220, 220, 220, 255)
        };

        public static Color Text(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Uncommon => new Color32(136, 240, 155, 255),
            EquipmentRarity.Rare => new Color32(142, 204, 255, 255),
            EquipmentRarity.Epic => new Color32(218, 172, 255, 255),
            EquipmentRarity.Legendary => new Color32(255, 206, 106, 255),
            EquipmentRarity.Mythic => new Color32(255, 152, 152, 255),
            _ => new Color32(225, 229, 234, 255)
        };

        public static Color Text(HeroRarity rarity) => Text(rarity switch
        {
            HeroRarity.Uncommon => EquipmentRarity.Uncommon,
            HeroRarity.Prismatic => EquipmentRarity.Mythic,
            HeroRarity.Rare => EquipmentRarity.Rare,
            HeroRarity.Epic => EquipmentRarity.Epic,
            HeroRarity.Legendary => EquipmentRarity.Legendary,
            _ => EquipmentRarity.Common
        });

        public static string HeroName(HeroDefinition hero) => Tint(hero.HeroName, Text(hero.CurrentRarity));

        public static string HeroLabel(HeroRarity rarity)
        {
            string label = rarity switch
            {
                HeroRarity.Uncommon => "Poco común",
                HeroRarity.Prismatic => "Prismático",
                HeroRarity.Rare => "Raro",
                HeroRarity.Epic => "Épico",
                HeroRarity.Legendary => "Legendario",
                _ => "Común"
            };
            return Tint(label, Text(rarity));
        }

        public static string Tint(string value, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{value}</color>";
    }
}
