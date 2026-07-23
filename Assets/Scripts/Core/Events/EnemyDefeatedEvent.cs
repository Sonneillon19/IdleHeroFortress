using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EnemyDefeatedEvent
    {
        public GameObject EnemyObject { get; }
        public EnemyDefinition EnemyDefinition { get; }
        public EncounterRuntime Encounter { get; }
        public int DefeatSequence { get; }

        public EnemyDefeatedEvent(
            GameObject enemyObject,
            EnemyDefinition enemyDefinition,
            EncounterRuntime encounter,
            int defeatSequence)
        {
            EnemyObject = enemyObject;
            EnemyDefinition = enemyDefinition;
            Encounter = encounter;
            DefeatSequence = Mathf.Max(0, defeatSequence);
        }
    }
}
