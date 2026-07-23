using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    /// <summary>
    /// Applies resolved loot to destination systems. Resolution and granting intentionally remain
    /// separate operations so simulations, previews and server validation can resolve without mutating save data.
    /// </summary>
    public sealed class LootGrantService : MonoBehaviour
    {
        public static LootGrantService Instance { get; private set; }

        [Header("Safety")]
        [Min(1)]
        [SerializeField] private int maxEquipmentInstancesPerResult = 50;

        [SerializeField] private bool logSuccessfulGrants = true;

        private readonly List<ILootGrantHandler> handlers = new();
        private readonly ResourceLootGrantHandler resourceHandler = new();
        private readonly EquipmentLootGrantHandler equipmentHandler = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RegisterBuiltInHandlers();
            RegisterChildHandlers();

            if (GetComponentInParent<LootSystemsRoot>() == null)
            {
                if (transform.parent != null)
                    transform.SetParent(null);

                DontDestroyOnLoad(gameObject);
            }
        }

        public bool RegisterHandler(ILootGrantHandler handler)
        {
            if (handler == null || handlers.Contains(handler))
                return false;

            // New custom handlers are evaluated before built-ins. This allows future specialized
            // behavior to override a broad handler without changing LootGrantService.
            handlers.Insert(0, handler);
            return true;
        }

        public bool UnregisterHandler(ILootGrantHandler handler)
        {
            return handler != null && handlers.Remove(handler);
        }

        public LootGrantResult Grant(LootResult result, LootContext context)
        {
            context ??= new LootContext("Unknown");

            LootGrantResult validationFailure = Validate(result);
            if (validationFailure != null)
                return PublishResult(context, validationFailure);

            ILootGrantHandler handler = FindHandler(result.Definition);
            if (handler == null)
            {
                return PublishResult(
                    context,
                    LootGrantResult.Failure(
                        result,
                        LootGrantStatus.UnsupportedLootType,
                        $"No loot grant handler is registered for {result.LootType}."));
            }

            try
            {
                LootGrantResult grantResult = handler.Grant(result, context)
                    ?? LootGrantResult.Failure(
                        result,
                        LootGrantStatus.HandlerRejected,
                        $"{handler.GetType().Name} returned no result.");

                return PublishResult(context, grantResult);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return PublishResult(
                    context,
                    LootGrantResult.Failure(
                        result,
                        LootGrantStatus.Exception,
                        $"{handler.GetType().Name} threw {exception.GetType().Name}: {exception.Message}"));
            }
        }

        public LootGrantBatchReport GrantAll(
            IReadOnlyList<LootResult> lootResults,
            LootContext context)
        {
            context ??= new LootContext("Unknown");

            if (lootResults == null || lootResults.Count == 0)
            {
                LootGrantBatchReport emptyReport = LootGrantBatchReport.Empty();
                EventBus.Publish(new LootBatchGrantedEvent(context, emptyReport));
                return emptyReport;
            }

            List<LootGrantResult> grantResults = new(lootResults.Count);
            for (int index = 0; index < lootResults.Count; index++)
                grantResults.Add(Grant(lootResults[index], context));

            // ResourceSystem mutates the active SaveData but does not force disk I/O for every Add.
            // Persist once at the end of the batch. Equipment grants may already save through InventoryService;
            // this final save also makes mixed reward batches durable as one completed operation.
            SaveManager.Instance?.TrySave(logSuccess: false);

            LootGrantBatchReport report = new(grantResults);
            EventBus.Publish(new LootBatchGrantedEvent(context, report));
            return report;
        }

        private void RegisterBuiltInHandlers()
        {
            handlers.Clear();
            handlers.Add(resourceHandler);
            handlers.Add(equipmentHandler);
        }

        private void RegisterChildHandlers()
        {
            MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);
            for (int index = 0; index < behaviours.Length; index++)
            {
                if (behaviours[index] != this && behaviours[index] is ILootGrantHandler customHandler)
                    RegisterHandler(customHandler);
            }
        }

        private ILootGrantHandler FindHandler(LootDefinition definition)
        {
            for (int index = 0; index < handlers.Count; index++)
            {
                ILootGrantHandler handler = handlers[index];
                if (handler != null && handler.CanHandle(definition))
                    return handler;
            }

            return null;
        }

        private LootGrantResult Validate(LootResult result)
        {
            if (result == null || !result.IsValid)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.InvalidResult,
                    "Cannot grant a null or invalid LootResult.");
            }

            if (result.LootType == LootType.Equipment && result.Amount > maxEquipmentInstancesPerResult)
            {
                return LootGrantResult.Failure(
                    result,
                    LootGrantStatus.HandlerRejected,
                    $"Equipment amount {result.Amount} exceeds the safety limit of {maxEquipmentInstancesPerResult}.");
            }

            return null;
        }

        private LootGrantResult PublishResult(LootContext context, LootGrantResult grantResult)
        {
            if (grantResult.IsSuccess || grantResult.IsPartialSuccess)
            {
                EventBus.Publish(new LootGrantedEvent(context, grantResult));

                if (logSuccessfulGrants)
                    Debug.Log($"[LootGrantService] {grantResult}", this);
            }
            else
            {
                EventBus.Publish(new LootGrantFailedEvent(context, grantResult));
                Debug.LogWarning($"[LootGrantService] {grantResult}", this);
            }

            return grantResult;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
