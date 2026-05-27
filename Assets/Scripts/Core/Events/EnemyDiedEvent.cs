using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EnemyDiedEvent
    {
        public readonly GameObject EnemyObject;
        public readonly int GoldReward;

        public EnemyDiedEvent(GameObject enemyObject, int goldReward)
        {
            EnemyObject = enemyObject;
            GoldReward = goldReward;
        }
    }
}