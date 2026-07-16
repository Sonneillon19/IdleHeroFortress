using System.Collections;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Gameplay.Encounters;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Presentation
{
    [DefaultExecutionOrder(-50)]
    public sealed class ExpeditionPresentationController : MonoBehaviour
    {
        public static ExpeditionPresentationController Instance { get; private set; }

        [Header("Transition")]
        [SerializeField, Min(0f)] private float transitionDuration = 0.45f;
        [SerializeField, Min(0f)] private float distancePerEncounter = 1.25f;
        [SerializeField] private Vector3 localTravelDirection = new(0f, 0f, -1f);
        [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Layers")]
        [SerializeField] private ExpeditionParallaxLayer[] parallaxLayers;

        [Header("Behavior")]
        [SerializeField] private bool transitionBeforeFirstEncounter;
        [SerializeField] private bool useUnscaledTime;
        [SerializeField] private bool logTransitions;

        private Coroutine transitionCoroutine;
        private Coroutine synchronizationCoroutine;
        private EncounterRuntime lastPreparedEncounter;
        private EncounterRuntime readyEncounter;
        private EncounterOutcome previousOutcome = EncounterOutcome.None;
        private bool hasPresentedEncounter;

        public bool IsTransitioning => transitionCoroutine != null;
        public static bool IsAvailable => Instance != null && Instance.isActiveAndEnabled;

        public bool IsReadyFor(EncounterRuntime encounter)
        {
            return encounter != null && readyEncounter == encounter;
        }

        public void EnsurePresentation(EncounterRuntime encounter)
        {
            if (encounter == null || !isActiveAndEnabled)
                return;

            if (IsReadyFor(encounter))
                return;

            if (encounter != lastPreparedEncounter)
            {
                OnEncounterPrepared(new EncounterPreparedEvent(encounter));
                return;
            }

            // The encounter was already accepted but no ready signal has been
            // produced yet. If no transition is running, complete the handshake
            // immediately instead of leaving the spawner waiting forever.
            if (transitionCoroutine == null)
                CompletePresentation(encounter, ResolveDirection());
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            NormalizeTravelDirection();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Subscribe<EncounterResolvedEvent>(OnEncounterResolved);

            synchronizationCoroutine = StartCoroutine(SynchronizeWithCurrentEncounter());
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EncounterPreparedEvent>(OnEncounterPrepared);
            EventBus.Unsubscribe<EncounterResolvedEvent>(OnEncounterResolved);

            if (synchronizationCoroutine != null)
            {
                StopCoroutine(synchronizationCoroutine);
                synchronizationCoroutine = null;
            }

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnValidate()
        {
            transitionDuration = Mathf.Max(0f, transitionDuration);
            distancePerEncounter = Mathf.Max(0f, distancePerEncounter);
            NormalizeTravelDirection();
        }


        private IEnumerator SynchronizeWithCurrentEncounter()
        {
            // Additive scene loading can prepare the first encounter before this
            // presentation component finishes subscribing to EventBus. Waiting one
            // frame lets every scene object finish Awake/OnEnable, then we reconcile
            // against the authoritative runtime state.
            yield return null;

            EncounterRuntime currentEncounter = EncounterDirector.Instance?.CurrentEncounter;
            if (currentEncounter != null && currentEncounter != lastPreparedEncounter)
                OnEncounterPrepared(new EncounterPreparedEvent(currentEncounter));

            synchronizationCoroutine = null;
        }

        private void OnEncounterPrepared(EncounterPreparedEvent eventData)
        {
            EncounterRuntime encounter = eventData.Encounter;
            if (encounter == null || encounter == lastPreparedEncounter)
                return;

            lastPreparedEncounter = encounter;
            readyEncounter = null;

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }

            ExpeditionTransitionDirection direction = ResolveDirection();
            bool shouldTransition = transitionDuration > 0f &&
                                    distancePerEncounter > 0f &&
                                    direction != ExpeditionTransitionDirection.None &&
                                    (hasPresentedEncounter || transitionBeforeFirstEncounter);

            if (!shouldTransition)
            {
                CompletePresentation(encounter, direction);
                return;
            }

            transitionCoroutine = StartCoroutine(TransitionRoutine(encounter, direction));
        }

        private void OnEncounterResolved(EncounterResolvedEvent eventData)
        {
            if (eventData.Result == null)
                return;

            previousOutcome = eventData.Result.Outcome;
        }

        private IEnumerator TransitionRoutine(
            EncounterRuntime encounter,
            ExpeditionTransitionDirection direction)
        {
            float signedDistance = direction == ExpeditionTransitionDirection.Retreat
                ? -distancePerEncounter
                : distancePerEncounter;

            Vector3 offset = localTravelDirection * signedDistance;
            ExpeditionParallaxLayer[] validLayers = GetValidLayers();
            Vector3[] startPositions = new Vector3[validLayers.Length];
            Vector3[] targetPositions = new Vector3[validLayers.Length];

            for (int i = 0; i < validLayers.Length; i++)
            {
                startPositions[i] = validLayers[i].LocalPosition;
                targetPositions[i] = startPositions[i] + offset * validLayers[i].MovementMultiplier;
            }

            EventBus.Publish(new EncounterTransitionStartedEvent(
                encounter,
                direction,
                transitionDuration));

            if (logTransitions)
            {
                Debug.Log(
                    $"[ExpeditionPresentation] {direction} transition for " +
                    $"'{encounter.RuntimeId}' ({transitionDuration:0.00}s).",
                    this);
            }

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                if (encounter != EncounterDirector.Instance?.CurrentEncounter)
                {
                    transitionCoroutine = null;
                    yield break;
                }

                elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                float normalized = Mathf.Clamp01(elapsed / transitionDuration);
                float curved = movementCurve != null ? movementCurve.Evaluate(normalized) : normalized;

                for (int i = 0; i < validLayers.Length; i++)
                {
                    if (validLayers[i] != null)
                        validLayers[i].SetLocalPosition(Vector3.LerpUnclamped(startPositions[i], targetPositions[i], curved));
                }

                yield return null;
            }

            for (int i = 0; i < validLayers.Length; i++)
            {
                if (validLayers[i] != null)
                    validLayers[i].SetLocalPosition(targetPositions[i]);
            }

            transitionCoroutine = null;
            CompletePresentation(encounter, direction);
        }

        private void CompletePresentation(
            EncounterRuntime encounter,
            ExpeditionTransitionDirection direction)
        {
            hasPresentedEncounter = true;
            previousOutcome = EncounterOutcome.None;
            readyEncounter = encounter;

            EventBus.Publish(new EncounterTransitionCompletedEvent(encounter, direction));
            EventBus.Publish(new EncounterPresentationReadyEvent(encounter));
        }

        private ExpeditionTransitionDirection ResolveDirection()
        {
            return previousOutcome switch
            {
                EncounterOutcome.Escaped => ExpeditionTransitionDirection.Retreat,
                EncounterOutcome.Failure => ExpeditionTransitionDirection.Retreat,
                EncounterOutcome.Victory => ExpeditionTransitionDirection.Forward,
                _ => hasPresentedEncounter
                    ? ExpeditionTransitionDirection.Forward
                    : ExpeditionTransitionDirection.None
            };
        }

        private ExpeditionParallaxLayer[] GetValidLayers()
        {
            if (parallaxLayers == null || parallaxLayers.Length == 0)
                return System.Array.Empty<ExpeditionParallaxLayer>();

            int validCount = 0;
            for (int i = 0; i < parallaxLayers.Length; i++)
            {
                if (parallaxLayers[i] != null)
                    validCount++;
            }

            ExpeditionParallaxLayer[] result = new ExpeditionParallaxLayer[validCount];
            int index = 0;
            for (int i = 0; i < parallaxLayers.Length; i++)
            {
                if (parallaxLayers[i] != null)
                    result[index++] = parallaxLayers[i];
            }

            return result;
        }

        private void NormalizeTravelDirection()
        {
            if (localTravelDirection.sqrMagnitude <= 0.0001f)
                localTravelDirection = new Vector3(0f, 0f, -1f);
            else
                localTravelDirection.Normalize();
        }
    }
}
