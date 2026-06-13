using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public static class HeroFinder
    {
        public static List<HeroUnit> GetAllHeroes()
        {
            HeroUnit[] heroes = Object.FindObjectsByType<HeroUnit>(
                FindObjectsSortMode.None);

            return new List<HeroUnit>(heroes);
        }
    }
}