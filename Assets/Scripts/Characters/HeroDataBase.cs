using System.Collections.Generic;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    [CreateAssetMenu(
        fileName = "HeroDatabase",
        menuName = "Idle Hero Fortress/Hero Database")]
    public sealed class HeroDatabase : ScriptableObject
    {
        [SerializeField] private List<HeroDefinition> heroes = new();

        public IReadOnlyList<HeroDefinition> Heroes => heroes;

        internal HeroDefinition RecruitAfterVictory(SaveData save, string territoryId, int clearedWave)
        {
            foreach (var hero in heroes)
            {
                if (hero == null || !hero.IsStoryRecruit || hero.StoryTerritoryId != territoryId ||
                    hero.RecruitAfterWave != clearedWave || save.UnlockedHeroes.Contains(hero.HeroId))
                    continue;

                save.RecruitStoryHero(hero.HeroId);
                return hero;
            }
            return null;
        }

        public HeroDefinition GetHeroById(string heroId)
        {
            foreach (HeroDefinition hero in heroes)
            {
                if (hero != null && hero.HeroId == heroId)
                {
                    return hero;
                }
            }

            Debug.LogWarning($"[HeroDatabase] Hero not found: {heroId}");
            return null;
        }

        public HeroDefinition GetRandomHero()
        {
            if (heroes == null || heroes.Count == 0)
            {
                Debug.LogWarning("[HeroDatabase] No heroes registered.");
                return null;
            }

            int index = Random.Range(0, heroes.Count);
            return heroes[index];
        }
    }
}
