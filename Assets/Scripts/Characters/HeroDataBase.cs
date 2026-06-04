using System.Collections.Generic;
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