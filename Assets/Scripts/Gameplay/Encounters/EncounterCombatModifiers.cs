using IdleHeroFortress.Characters;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public static class EncounterCombatModifiers
    {
        public static int ScaleOutgoingDamage(GameObject source, int baseDamage)
        {
            int safeDamage = Mathf.Max(0, baseDamage);
            EncounterContext context = EncounterDirector.Instance?.CurrentContext;

            if (context == null || source == null)
                return safeDamage;

            if (source.GetComponent<HeroUnit>() == null)
                return safeDamage;

            return Mathf.Max(
                safeDamage > 0 ? 1 : 0,
                Mathf.RoundToInt(safeDamage * context.HeroDamageMultiplier)
            );
        }
    }
}
