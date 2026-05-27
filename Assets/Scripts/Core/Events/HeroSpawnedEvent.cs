using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct HeroSpawnedEvent
    {
        public readonly string HeroId;
        public readonly GameObject HeroObject;

        public HeroSpawnedEvent(string heroId, GameObject heroObject)
        {
            HeroId = heroId;
            HeroObject = heroObject;
        }
    }
}