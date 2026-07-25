using System.Collections;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.UI.Loot
{
    public sealed class LootFeedUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private LootFeedEntryUI entryPrefab;

        [Header("Behavior")]
        [Min(1)] [SerializeField] private int maximumVisibleEntries = 5;
        [Min(0.1f)] [SerializeField] private float entryLifetime = 3f;
        [Min(0f)] [SerializeField] private float groupingWindow = 1.25f;

        private readonly List<LootFeedEntryUI> activeEntries = new();
        private bool warnedAboutMissingReferences;

        private void Awake()
        {
            ValidateReferences();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LootFeedEntryEvent>(OnLootFeedEntry);
            ValidateReferences();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LootFeedEntryEvent>(OnLootFeedEntry);
        }

        private void OnLootFeedEntry(LootFeedEntryEvent eventData)
        {
            if (!ValidateReferences())
                return;

            LootFeedEntryUI existing = FindGroupableEntry(eventData.GroupKey);
            if (existing != null)
            {
                existing.AddAmount(eventData.DisplayName, eventData.Amount);
                return;
            }

            LootFeedEntryUI entry = Instantiate(entryPrefab, contentRoot);
            entry.gameObject.SetActive(true);
            entry.Bind(
                eventData.GroupKey,
                eventData.DisplayName,
                eventData.Amount,
                eventData.Icon,
                eventData.HasEquipmentRarity,
                eventData.EquipmentRarity);

            activeEntries.Add(entry);
            TrimOverflow();
            StartCoroutine(RemoveAfterLifetime(entry));
        }

        private LootFeedEntryUI FindGroupableEntry(string groupKey)
        {
            if (string.IsNullOrWhiteSpace(groupKey) || groupingWindow <= 0f)
                return null;

            for (int index = activeEntries.Count - 1; index >= 0; index--)
            {
                LootFeedEntryUI entry = activeEntries[index];
                if (entry == null)
                {
                    activeEntries.RemoveAt(index);
                    continue;
                }

                if (entry.GroupKey == groupKey && Time.unscaledTime - entry.LastUpdatedAt <= groupingWindow)
                    return entry;
            }

            return null;
        }

        private IEnumerator RemoveAfterLifetime(LootFeedEntryUI entry)
        {
            while (entry != null && Time.unscaledTime - entry.LastUpdatedAt < entryLifetime)
                yield return null;

            RemoveEntry(entry);
        }

        private void TrimOverflow()
        {
            while (activeEntries.Count > Mathf.Max(1, maximumVisibleEntries))
                RemoveEntry(activeEntries[0]);
        }

        private void RemoveEntry(LootFeedEntryUI entry)
        {
            if (entry == null)
                return;

            activeEntries.Remove(entry);
            Destroy(entry.gameObject);
        }

        private bool ValidateReferences()
        {
            if (contentRoot != null && entryPrefab != null)
                return true;

            if (!warnedAboutMissingReferences)
            {
                warnedAboutMissingReferences = true;
                Debug.LogWarning(
                    "[LootFeedUI] Feed cannot display entries. Assign both Content Root and Entry Prefab.",
                    this);
            }

            return false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maximumVisibleEntries = Mathf.Max(1, maximumVisibleEntries);
            entryLifetime = Mathf.Max(0.1f, entryLifetime);
            groupingWindow = Mathf.Max(0f, groupingWindow);
        }
#endif
    }
}
