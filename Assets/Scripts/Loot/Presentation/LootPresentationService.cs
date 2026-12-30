using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.Loot.Presentation
{
    public sealed class LootPresentationService : MonoBehaviour
    {
        public static LootPresentationService Instance { get; private set; }

        [Header("Rules")]
        [SerializeField] private LootPresentationRuleSet ruleSet;

        [Header("Queue")]
        [Min(1)] [SerializeField] private int maximumQueuedRequests = 100;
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
            TryStartNext();
            return true;
        }

        public void SkipAll()
        {
            pending.Clear();
            if (current == null)
                return;

            LootPresentationRequest completed = current;
            current = null;
            EventBus.Publish(new LootPresentationCompletedEvent(completed, 0));
        }

        public void ReplayCurrent()
        {
            if (current != null)
                EventBus.Publish(new LootPresentationStartedEvent(current, pending.Count));
        }

        public void ClearPending(bool completeCurrent = false)
        {
            pending.Clear();
            if (completeCurrent)
                SkipAll();
        }

        private void OnLootGranted(LootGrantedEvent eventData)
        {
            LootGrantResult grant = eventData.GrantResult;
            LootResult result = grant?.LootResult;
            LootDefinition definition = result?.Definition;
            if (grant == null || !grant.HasGrantedAnything || definition == null || definition.LootType == LootType.Equipment)
                return;

            LootPresentationDecision decision = Resolve(definition.LootType);
            string displayName = string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.LootId
                : definition.DisplayName;

            if (decision.Mode == LootPresentationMode.None)
            {
                PublishEvaluation(displayName, definition.LootType, "Loot rule", decision, false);
                return;
            }

            if (decision.Mode == LootPresentationMode.Feed)
            {
                EventBus.Publish(new LootFeedEntryEvent(
                    definition.LootId,
                    displayName,
                    grant.GrantedAmount,
                    definition.Icon,
                    decision.Priority));
                PublishEvaluation(displayName, definition.LootType, "Loot rule", decision, true);
                return;
            }

            string amountText = grant.GrantedAmount > 1 ? $" x{ResourceAmountFormatter.FormatAmount(grant.GrantedAmount)}" : string.Empty;
            bool dispatched = Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                decision.Priority,
                definition.LootType,
                eventData.Context?.SourceId,
                "REWARD",
                definition.DisplayName + amountText,
                definition.LootType.ToString(),
                string.IsNullOrWhiteSpace(definition.Description) ? $"Added {ResourceAmountFormatter.FormatAmount(grant.GrantedAmount)}." : definition.Description,
                grant.GrantedAmount,
                definition.Icon,
                requestId: null,
                autoClose: decision.AutoClose,
                autoCloseDelay: decision.AutoCloseDelay));
            PublishEvaluation(displayName, definition.LootType, "Loot rule", decision, dispatched);
        }

        private void OnEquipmentInstanceGranted(EquipmentLootInstanceGrantedEvent eventData)
        {
            EquipmentDefinition definition = eventData.Definition;
            EquipmentInstance instance = eventData.Instance;
            if (definition == null || instance == null)
                return;

            LootPresentationDecision decision = ResolveEquipment(instance.Rarity);
            string displayName = string.IsNullOrWhiteSpace(definition.DisplayName) ? definition.EquipmentId : definition.DisplayName;

            if (decision.Mode == LootPresentationMode.None)
            {
                PublishEvaluation(displayName, LootType.Equipment, instance.Rarity.ToString(), decision, false);
                return;
            }

            if (decision.Mode == LootPresentationMode.Feed)
            {
                EventBus.Publish(new LootFeedEntryEvent(
                    $"equipment:{instance.InstanceId}",
                    displayName,
                    1,
                    definition.Icon,
                    decision.Priority,
                    true,
                    instance.Rarity));
                PublishEvaluation(displayName, LootType.Equipment, instance.Rarity.ToString(), decision, true);
                return;
            }

            bool dispatched = Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                decision.Priority,
                LootType.Equipment,
                eventData.Context?.SourceId,
                "EQUIPMENT FOUND",
                displayName,
                LootPresentationFormatter.FormatEquipmentClassification(definition, instance),
                LootPresentationFormatter.FormatEquipmentDetails(instance),
                1,
                definition.Icon,
                true,
                instance.Rarity,
                autoClose: decision.AutoClose,
                autoCloseDelay: decision.AutoCloseDelay));
            PublishEvaluation(displayName, LootType.Equipment, instance.Rarity.ToString(), decision, dispatched);
        }

        public void DebugPresentLoot(
            LootType lootType,
            string displayName,
            int amount,
            Sprite icon = null)
        {
            string safeName = string.IsNullOrWhiteSpace(displayName) ? lootType.ToString() : displayName;
            int safeAmount = Mathf.Max(1, amount);
            LootPresentationDecision decision = Resolve(lootType);

            if (decision.Mode == LootPresentationMode.None)
            {
                PublishEvaluation(safeName, lootType, "Debug", decision, false);
                return;
            }

            if (decision.Mode == LootPresentationMode.Feed)
            {
                EventBus.Publish(new LootFeedEntryEvent(
                    $"debug:{lootType}:{safeName}", safeName, safeAmount, icon, decision.Priority));
                PublishEvaluation(safeName, lootType, "Debug", decision, true);
                return;
            }

            string amountText = safeAmount > 1 ? $" x{ResourceAmountFormatter.FormatAmount(safeAmount)}" : string.Empty;
            bool dispatched = Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                decision.Priority,
                lootType,
                "Debug",
                "REWARD",
                safeName + amountText,
                lootType.ToString(),
                "Debug presentation routed through the active rule set.",
                safeAmount,
                icon,
                autoClose: decision.AutoClose,
                autoCloseDelay: decision.AutoCloseDelay));
            PublishEvaluation(safeName, lootType, "Debug", decision, dispatched);
        }

        public void DebugPresentEquipment(EquipmentRarity rarity, Sprite icon = null)
        {
            LootPresentationDecision decision = ResolveEquipment(rarity);
            string displayName = $"Debug {rarity} Sword";

            if (decision.Mode == LootPresentationMode.None)
            {
                PublishEvaluation(displayName, LootType.Equipment, $"Debug {rarity}", decision, false);
                return;
            }

            if (decision.Mode == LootPresentationMode.Feed)
            {
                EventBus.Publish(new LootFeedEntryEvent(
                    $"debug:equipment:{rarity}",
                    displayName,
                    1,
                    icon,
                    decision.Priority,
                    true,
                    rarity));
                PublishEvaluation(displayName, LootType.Equipment, $"Debug {rarity}", decision, true);
                return;
            }

            bool dispatched = Enqueue(new LootPresentationRequest(
                LootPresentationChannel.RewardPopup,
                decision.Priority,
                LootType.Equipment,
                "Debug",
                "EQUIPMENT FOUND",
                displayName,
                $"Weapon • {rarity} • 2 Affixes • Power 100",
                "DMG +8\nAttack Speed +5%",
                1,
                icon,
                true,
                rarity,
                autoClose: decision.AutoClose,
                autoCloseDelay: decision.AutoCloseDelay));
            PublishEvaluation(displayName, LootType.Equipment, $"Debug {rarity}", decision, dispatched);
        }

        private static void PublishEvaluation(
            string displayName,
            LootType lootType,
            string detail,
            LootPresentationDecision decision,
            bool wasDispatched)
        {
            EventBus.Publish(new LootPresentationEvaluatedEvent(
                displayName,
                lootType,
                detail,
                decision.Mode,
                decision.Priority,
                wasDispatched));
        }

        private LootPresentationDecision Resolve(LootType lootType)
        {
            if (ruleSet != null)
                return ruleSet.Resolve(lootType);

            return lootType == LootType.Resource
                ? new LootPresentationDecision(LootPresentationMode.None, LootPresentationPriority.Low)
                : new LootPresentationDecision(LootPresentationMode.RewardPopup, LootPresentationPriority.Normal);
        }

        private LootPresentationDecision ResolveEquipment(EquipmentRarity rarity)
        {
            if (ruleSet != null)
                return ruleSet.ResolveEquipment(rarity);

            return rarity >= EquipmentRarity.Rare
                ? new LootPresentationDecision(LootPresentationMode.RewardPopup, GetPriority(rarity))
                : new LootPresentationDecision(LootPresentationMode.Feed, LootPresentationPriority.Normal);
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
