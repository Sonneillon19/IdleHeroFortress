using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct SkillUsedEvent
    {
        public readonly string SkillId;
        public readonly GameObject CasterObject;

        public SkillUsedEvent(string skillId, GameObject casterObject)
        {
            SkillId = skillId;
            CasterObject = casterObject;
        }
    }
}