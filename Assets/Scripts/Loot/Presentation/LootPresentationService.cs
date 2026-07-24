using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Runtime;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    public sealed class LootPresentationService : MonoBehaviour
    {
        public static LootPresentationService Instance { get; private set; }

        [Header("Queue")]
        [Min(1)]
        [SerializeField] private int maximumQueuedRequests = 100;
        [SerializeField] private bool logQueueActivity;

        private readonly List<LootPresentationRequest> pending = new();
        private LootPresentationRequest current;

        public LootPresentationRequest Current => current;
        public int PendingCount => pending.Count;
        public bool IsPresenting => current != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LootGrantedEvent>(OnLootGranted);
            EventBus.Subscribe<EquipmentLootInstanceGrantedEvent>(OnEquipmentInstanceGranted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LootGrantedEvent>(OnLootGranted);
            EventBus.Unsubscribe<EquipmentLootInstanceGrantedEvent>(OnEquipmentInstanceGranted);
        }

        public bool Enqueue(LootPresentationRequest request)
        {
            if (request == null || request.Channel == LootPresentationChannel.None)
                return false;

            int totalQueued = pending.Count + (current != null ? 1 : 0);
            if (totalQueued >= Mathf.Max(1, maximumQueuedRequests))
            {
                Debug.LogWarning("[LootPresentationService] Queue limit reached. Presentation request ignored.", this);
                return false;
            }

            InsertByPriority(request);
            EventBus.Publish(new LootPresentationEnqueuedEvent(request, pending.Count));

            if (logQueueActivity)
                Debug.Log($"[LootPresentationService] Enqueued {request.DisplayName}. Pending={pending.Count}", this);

            TryStartNext();
            return true;
        }

        public bool CompleteCurrent(string requestId)
        {
            if (current == null || string.IsNullOrWhiteSpace(requestId) || current.RequestId != requestId)
                return false;

            LootPresentationRequest completed = current;
            current = null;
            EventBus.Publish(new LootPresentationCompletedEvent(completed, pending.Count));

            if (logQueueActivity)
                Debug.Log($"[LootPresentationService] Completed {completed.DisplayName}. Pending={pending.Count}", this);

            TryStartNext();
            return true;
        }

        public void ReplayCurrent()
        {
            if (current != null)
                EventBus.Publish(new LootPresentationStartedEvent(current, pending.Count));
        }

        public void ClearPending(bool completeCurrent = false)
        {
            pending.Clear();
            if (completeCurrent && current != null)
            {
                LootPresentationRequest completed = current;
                current = null;
                EventBus.Publish(new LootPresentationCompletedEvent(completed, 0));
            }
        }

        private void OnLootGranted(LootGrantedEvent eventData)
        {
            LootGrantResult grant = eventData.GrantResult;
            LootResult result = grant?.LootResult;
            LootDefinition definition = result?.Definition;

            if (grant == null || !grant.HasGrantedAnything || definition == null)
                return;

            // Equipment is presented from EquipmentLootInstanceGrantedEvent so each generated instance
            // preserves its actual rarity, power and affixes. Ignoring the generic event avoids duplicates.
            if (definition.LootType == LootType.Equipment)
                return;

            // Frequent resources such as enemy gold must not interrupt gameplay
            // with a modal popup after every kill.
            if (definition.LootType == LootType.Resource)
                return;

            string amountText = grant.GrantedAmount > 1
                ? $" x{grant.GrantedAmount}"
                : string.Empty;

            Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                LootPresentationPriority.Normal,
                definition.LootType,
                eventData.Context?.SourceId,
                "REWARD",
                definition.DisplayName + amountText,
                definition.LootType.ToString(),
                string.IsNullOrWhiteSpace(definition.Description)
                    ? $"Added {grant.GrantedAmount}."
                    : definition.Description,
                grant.GrantedAmount,
                definition.Icon));
        }

        private void OnEquipmentInstanceGranted(EquipmentLootInstanceGrantedEvent eventData)
        {
            EquipmentDefinition definition = eventData.Definition;
            EquipmentInstance instance = eventData.Instance;
            if (definition == null || instance == null)
                return;

            Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                GetPriority(instance.Rarity),
                LootType.Equipment,
                eventData.Context?.SourceId,
                "EQUIPMENT FOUND",
                string.IsNullOrWhiteSpace(definition.DisplayName) ? definition.EquipmentId : definition.DisplayName,
                LootPresentationFormatter.FormatEquipmentClassification(definition, instance),
                LootPresentationFormatter.FormatEquipmentDetails(instance),
                1,
                definition.Icon,
                true,
                instance.Rarity));
        }

        private void InsertByPriority(LootPresentationRequest request)
        {
            int insertionIndex = pending.Count;
            for (int index = 0; index < pending.Count; index++)
            {
                if (request.Priority > pending[index].Priority)
                {
                    insertionIndex = index;
                    break;
                }
            }
            pending.Insert(insertionIndex, request);
        }

        private void TryStartNext()
        {
            if (current != null || pending.Count == 0)
                return;

            current = pending[0];
            pending.RemoveAt(0);
            EventBus.Publish(new LootPresentationStartedEvent(current, pending.Count));
        }

        private static LootPresentationPriority GetPriority(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Mythic => LootPresentationPriority.Critical,
            EquipmentRarity.Legendary => LootPresentationPriority.High,
            EquipmentRarity.Epic => LootPresentationPriority.High,
            _ => LootPresentationPriority.Normal
        };

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
