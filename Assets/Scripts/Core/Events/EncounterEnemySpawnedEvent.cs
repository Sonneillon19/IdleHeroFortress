using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EncounterEnemySpawnedEvent
    {
        public readonly EncounterRuntime Encounter;
        public readonly GameObject EnemyObject;

        public EncounterEnemySpawnedEvent(
            EncounterRuntime encounter,
            GameObject enemyObject)
        {
            Encounter = encounter;
            EnemyObject = enemyObject;
        }
    }
}
