using System.Collections;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Enemies
{
    /// <summary>
    /// Handles simple enemy respawn for combat testing.
    /// </summary>
    public sealed class EnemyRespawnComponent : MonoBehaviour
    {
        [Header("Respawn Settings")]
        [SerializeField] private float respawnDelay = 2f;

        private HealthComponent healthComponent;
        private Coroutine respawnCoroutine;

        private void Awake()
        {
            healthComponent = GetComponent<HealthComponent>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnEnemyDied(EnemyDiedEvent eventData)
        {
            if (eventData.EnemyObject != gameObject)
                return;

            if (respawnCoroutine != null)
                return;

            respawnCoroutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(respawnDelay);

            healthComponent.ResetHealth();
            gameObject.SetActive(true);

            respawnCoroutine = null;
        }
    }
}