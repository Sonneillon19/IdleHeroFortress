using UnityEngine;

namespace IdleHeroFortress.Core.Events
{
    public readonly struct EnemyDiedEvent
    {
        public readonly GameObject EnemyObject;
        public readonly long GoldReward;

        public EnemyDiedEvent(GameObject enemyObject, long goldReward)
        {
            EnemyObject = enemyObject;
            GoldReward = goldReward;
        }
    }
}
