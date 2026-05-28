using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Central manager responsible for controlling gameplay speed.
    ///
    /// Gameplay systems should read time values from this manager instead of
    /// directly depending on Unity's Time.timeScale.
    /// </summary>
    public sealed class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Header("Speed Settings")]
        [SerializeField] private float defaultSpeed = 1f;
        [SerializeField] private float maxSpeed = 4f;

        public float CurrentSpeed { get; private set; }
        public float DeltaTime => Time.deltaTime * CurrentSpeed;
        public float FixedDeltaTime => Time.fixedDeltaTime * CurrentSpeed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);

            CurrentSpeed = defaultSpeed;
        }

        /// <summary>
        /// Sets the gameplay speed multiplier.
        /// </summary>
        /// <param name="newSpeed">The new speed multiplier.</param>
        public void SetSpeed(float newSpeed)
        {
            float clampedSpeed = Mathf.Clamp(newSpeed, 0f, maxSpeed);

            if (Mathf.Approximately(CurrentSpeed, clampedSpeed))
                return;

            float previousSpeed = CurrentSpeed;
            CurrentSpeed = clampedSpeed;

            EventBus.Publish(new GameSpeedChangedEvent(previousSpeed, CurrentSpeed));
        }

        /// <summary>
        /// Resets gameplay speed to the default configured value.
        /// </summary>
        public void ResetSpeed()
        {
            SetSpeed(defaultSpeed);
        }

        /// <summary>
        /// Pauses gameplay systems that depend on TimeManager.
        /// </summary>
        public void Pause()
        {
            SetSpeed(0f);
        }

        /// <summary>
        /// Restores gameplay speed after pause.
        /// </summary>
        public void Resume()
        {
            ResetSpeed();
        }

        private void OnApplicationQuit()
        {
            Instance = null;
        }
    }
}