using IdleHeroFortress.Managers;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    [CreateAssetMenu(
        fileName = "HeroDefinition",
        menuName = "Idle Hero Fortress/Hero Definition")]
    public sealed class HeroDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string HeroId;
        [Header("Role")]
        public HeroRole Role;
        public string HeroName;
        [TextArea]
        public string Description;

        [Header("Combat")]
        public float AttackCooldown = 1f;
        public float AttackRange = 6f;

        [Header("Visuals")]
        public GameObject HeroPrefab;
        public Sprite Portrait;
        public Sprite CombatSprite;
        public Color VisualTint = Color.white;

        [Header("Progression")]
        public HeroRarity Rarity;
        public bool ExcludeFromChests;
        public string StoryTerritoryId;
        [Min(0)] public int RecruitAfterWave;
        internal bool IsStoryRecruit => RecruitAfterWave > 0 && !string.IsNullOrWhiteSpace(StoryTerritoryId);
        internal bool IsCollectible => !ExcludeFromChests && HeroPrefab != null && !string.IsNullOrWhiteSpace(HeroId);
        public const int PiecesPerEvolution = 3;
        public const int MaxRarityCompensation = 5;
        private static readonly HeroRarity[] EvolutionOrder =
        {
            HeroRarity.Common, HeroRarity.Uncommon, HeroRarity.Rare,
            HeroRarity.Epic, HeroRarity.Legendary, HeroRarity.Prismatic
        };
        internal static int MaxEvolutionSteps => EvolutionOrder.Length - 1;

        public HeroRarity CurrentRarity => GetRarity(SaveManager.Instance?.CurrentSave);
        public HeroRarityStats Stats => HeroRarityTable.Get(CurrentRarity);

        public HeroRarity GetRarity(SaveData save)
        {
            int start = System.Array.IndexOf(EvolutionOrder, Rarity);
            int steps = save?.FindHeroProgress(HeroId)?.EvolutionSteps ?? 0;
            return EvolutionOrder[Mathf.Clamp(start + steps, 0, MaxEvolutionSteps)];
        }

        internal HeroRewardKind GrantReward(SaveData save)
        {
            HeroProgressData progress = save.GetOrCreateHeroProgress(HeroId);
            if (!save.UnlockedHeroes.Contains(HeroId))
            {
                save.AddUnlockedHeroIfMissing(HeroId);
                return HeroRewardKind.Unlocked;
            }

            if (GetRarity(save) == HeroRarity.Prismatic)
            {
                save.CreditResource(ResourceType.Gems, MaxRarityCompensation, out _);
                return HeroRewardKind.Gems;
            }

            progress.EvolutionPieces++;
            if (progress.EvolutionPieces < PiecesPerEvolution)
                return HeroRewardKind.Piece;

            progress.EvolutionPieces = 0;
            progress.EvolutionSteps++;
            return HeroRewardKind.Evolved;
        }

        [Header("Materials")]
        public Material HeroMaterial;

        [Header("Skill")]
        public string SkillName;
        [TextArea] public string SkillDescription;
        public HeroSkillType SkillType;
        [Min(0)] public int SkillPowerPerRank;
    }

    internal enum HeroRewardKind { Unlocked, Piece, Evolved, Gems }
}
