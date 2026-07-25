using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.UI.Debugging
{
    /// <summary>Temporary inspector monitor for unified hero state events.</summary>
    public sealed class HeroStateDebugMonitor : MonoBehaviour
    {
        [Header("Runtime (read only)")]
        [SerializeField] private int eventsReceived;
        [SerializeField] private string lastHeroId;
        [SerializeField] private HeroStateChangeReason lastReason;
        [SerializeField] private string lastDetail;

        [Header("Diagnostics")]
        [SerializeField] private bool logToConsole = true;

        private void OnEnable()
        {
            EventBus.Subscribe<HeroStateChangedEvent>(HandleStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HeroStateChangedEvent>(HandleStateChanged);
        }

        private void HandleStateChanged(HeroStateChangedEvent eventData)
        {
            eventsReceived++;
            lastHeroId = eventData.AffectsAllHeroes ? "ALL" : eventData.HeroId;
            lastReason = eventData.Reason;
            lastDetail = eventData.Detail;

            if (logToConsole)
            {
                Debug.Log(
                    $"[HeroStateDebug] {lastHeroId} | {lastReason} | {lastDetail}",
                    this);
            }
        }
    }
}
