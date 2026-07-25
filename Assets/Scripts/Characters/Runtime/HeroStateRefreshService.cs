using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Characters.Runtime
{
    /// <summary>
    /// Compatibility bridge that converts the existing specific hero events into
    /// one extensible HeroStateChangedEvent. It does not replace or duplicate grants,
    /// saves, deployment, or the current HeroUnit synchronization handlers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeroStateRefreshService : MonoBehaviour
    {
        [Header("Diagnostics")]
        [SerializeField] private bool logStateChanges;

        private void OnEnable()
        {
            EventBus.Subscribe<HeroLevelChangedEvent>(HandleLevelChanged);
            EventBus.Subscribe<HeroEquipmentChangedEvent>(HandleEquipmentChanged);
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HeroLevelChangedEvent>(HandleLevelChanged);
            EventBus.Unsubscribe<HeroEquipmentChangedEvent>(HandleEquipmentChanged);
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        public void RequestHeroRefresh(string heroId, string detail = null)
        {
            Publish(new HeroStateChangedEvent(
                heroId,
                HeroStateChangeReason.ManualRefresh,
                detail));
        }

        public void RequestFullRefresh(string detail = null)
        {
            Publish(new HeroStateChangedEvent(
                string.Empty,
                HeroStateChangeReason.FullRefresh,
                detail));
        }

        [ContextMenu("Debug/Request Full Hero Refresh")]
        private void DebugRequestFullRefresh()
        {
            RequestFullRefresh("Debug context menu");
        }

        private void HandleLevelChanged(HeroLevelChangedEvent eventData)
        {
            Publish(new HeroStateChangedEvent(
                eventData.HeroId,
                HeroStateChangeReason.Level,
                $"Level {eventData.PreviousLevel} -> {eventData.NewLevel} ({eventData.Reason})"));
        }

        private void HandleEquipmentChanged(HeroEquipmentChangedEvent eventData)
        {
            Publish(new HeroStateChangedEvent(
                eventData.HeroId,
                HeroStateChangeReason.Equipment,
                eventData.Reason));
        }

        private void HandleArmyChanged(ArmyChangedEvent eventData)
        {
            // Army changes can affect several deployed heroes at once.
            Publish(new HeroStateChangedEvent(
                string.Empty,
                HeroStateChangeReason.Army,
                eventData.Reason));
        }

        private void Publish(HeroStateChangedEvent eventData)
        {
            EventBus.Publish(eventData);

            if (logStateChanges)
            {
                string target = eventData.AffectsAllHeroes ? "ALL" : eventData.HeroId;
                Debug.Log(
                    $"[HeroStateRefreshService] {target} | {eventData.Reason} | {eventData.Detail}",
                    this);
            }
        }
    }
}
