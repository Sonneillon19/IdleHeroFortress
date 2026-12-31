using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Loot
{
    public sealed class LootService : MonoBehaviour
    {
        public static LootService Instance { get; private set; }

        private readonly LootResolver resolver = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Preferred setup: LootService remains inside a persistent
            // LootSystemsRoot together with debug and future loot services.
            if (GetComponentInParent<LootSystemsRoot>() == null)
            {
                if (transform.parent != null)
                    transform.SetParent(null);

                DontDestroyOnLoad(gameObject);
            }
        }

        public IReadOnlyList<LootResult> Resolve(LootTable table, LootContext context, SaveData victorySave = null)
        {
            if (table == null)
            {
                Debug.LogWarning("[LootService] Cannot resolve a null LootTable.", this);
                return new List<LootResult>();
            }

            context ??= new LootContext("Unknown");
            IReadOnlyList<LootResult> results = resolver.Resolve(table, context, victorySave);
            EventBus.Publish(new LootResolvedEvent(table, context, results));
            return results;
        }

        public LootGrantBatchReport ResolveAndGrant(LootTable table, LootContext context, SaveData victorySave = null)
        {
            context ??= new LootContext("Unknown");
            IReadOnlyList<LootResult> results = Resolve(table, context, victorySave);

            if (LootGrantService.Instance == null)
            {
                Debug.LogWarning(
                    "[LootService] Loot was resolved but cannot be granted because LootGrantService.Instance is null.",
                    this);
                return LootGrantBatchReport.Empty();
            }

            return LootGrantService.Instance.GrantAll(results, context);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
