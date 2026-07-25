using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    /// <summary>
    /// Optional runtime diagnostic component. Keep it during development and remove or disable it for release builds.
    /// The latest evaluated presentation remains visible in the Inspector while Play Mode is running.
    /// </summary>
    public sealed class LootPresentationDebugMonitor : MonoBehaviour
    {
        [SerializeField] private bool logToConsole = true;
        [SerializeField] private int evaluationsReceived;
        [SerializeField] private string lastReward;
        [SerializeField] private string lastLootType;
        [SerializeField] private string lastDetail;
        [SerializeField] private string lastMode;
        [SerializeField] private string lastPriority;
        [SerializeField] private bool lastWasDispatched;

        private void OnEnable()
        {
            EventBus.Subscribe<LootPresentationEvaluatedEvent>(OnEvaluated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LootPresentationEvaluatedEvent>(OnEvaluated);
        }

        private void OnEvaluated(LootPresentationEvaluatedEvent eventData)
        {
            evaluationsReceived++;
            lastReward = eventData.DisplayName;
            lastLootType = eventData.LootType.ToString();
            lastDetail = eventData.Detail;
            lastMode = eventData.Mode.ToString();
            lastPriority = eventData.Priority.ToString();
            lastWasDispatched = eventData.WasDispatched;

            if (logToConsole)
            {
                Debug.Log(
                    $"[LootPresentation] {eventData.DisplayName} | {eventData.LootType} | {eventData.Detail} " +
                    $"=> {eventData.Mode} ({eventData.Priority}) | Dispatched={eventData.WasDispatched}",
                    this);
            }
        }

        [ContextMenu("Clear Diagnostic State")]
        private void ClearDiagnosticState()
        {
            evaluationsReceived = 0;
            lastReward = string.Empty;
            lastLootType = string.Empty;
            lastDetail = string.Empty;
            lastMode = string.Empty;
            lastPriority = string.Empty;
            lastWasDispatched = false;
        }
    }
}
