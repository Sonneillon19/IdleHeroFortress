using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Economy.Producers
{
    [CreateAssetMenu(
        fileName = "ProducerDatabase",
        menuName = "Idle Hero Fortress/Economy/Producer Database"
    )]
    public sealed class ProducerDatabase : ScriptableObject
    {
        [SerializeField] private List<ProducerDefinition> producers = new();

        public IReadOnlyList<ProducerDefinition> Producers => producers;

        public ProducerDefinition GetById(string producerId)
        {
            if (string.IsNullOrWhiteSpace(producerId))
                return null;

            foreach (ProducerDefinition producer in producers)
            {
                if (producer != null && producer.ProducerId == producerId)
                    return producer;
            }

            return null;
        }

        public List<ProducerDefinition> GetByBuildingId(string buildingId)
        {
            List<ProducerDefinition> results = new();

            if (string.IsNullOrWhiteSpace(buildingId))
                return results;

            foreach (ProducerDefinition producer in producers)
            {
                if (producer != null && producer.BuildingId == buildingId)
                    results.Add(producer);
            }

            results.Sort(CompareByTierThenId);
            return results;
        }

        private static int CompareByTierThenId(ProducerDefinition left, ProducerDefinition right)
        {
            if (left == null && right == null)
                return 0;

            if (left == null)
                return 1;

            if (right == null)
                return -1;

            int tierComparison = left.Tier.CompareTo(right.Tier);

            if (tierComparison != 0)
                return tierComparison;

            return string.CompareOrdinal(left.ProducerId, right.ProducerId);
        }
    }
}
