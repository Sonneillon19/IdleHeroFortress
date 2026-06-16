using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EnemyReachedBaseEvent
    {
        public readonly GameObject EnemyObject;

        public EnemyReachedBaseEvent(GameObject enemyObject)
        {
            EnemyObject = enemyObject;
        }
    }
}