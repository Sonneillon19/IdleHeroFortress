using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Progression.Territories
{
    [CreateAssetMenu(
        fileName = "TerritoryDatabase",
        menuName = "Idle Hero Fortress/Territories/Territory Database"
    )]
    public sealed class TerritoryDatabase : ScriptableObject
    {
        public TerritoryDefinition DefaultTerritory;
        public List<TerritoryDefinition> Territories = new();
        public const int RequiredClearedWave = 1000;

        public TerritoryDefinition Previous(TerritoryDefinition territory)
        {
            TerritoryDefinition previous = null;
            foreach (var current in Territories)
            {
                if (current == null) continue;
                if (current == territory) return previous;
                previous = current;
            }
            return null;
        }

        public TerritoryDefinition GetById(string territoryId)
        {
            if (string.IsNullOrWhiteSpace(territoryId))
                return null;

            for (int i = 0; i < Territories.Count; i++)
            {
                TerritoryDefinition territory = Territories[i];

                if (territory != null && string.Equals(
                        territory.TerritoryId,
                        territoryId,
                        StringComparison.Ordinal
                    ))
                {
                    return territory;
                }
            }

            return null;
        }

        public TerritoryDefinition GetDefault()
        {
            if (DefaultTerritory != null)
                return DefaultTerritory;

            for (int i = 0; i < Territories.Count; i++)
            {
                if (Territories[i] != null)
                    return Territories[i];
            }

            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            HashSet<string> ids = new(StringComparer.Ordinal);

            for (int i = 0; i < Territories.Count; i++)
            {
                TerritoryDefinition territory = Territories[i];

                if (territory == null || string.IsNullOrWhiteSpace(territory.TerritoryId))
                    continue;

                if (!ids.Add(territory.TerritoryId))
                {
                    Debug.LogWarning(
                        $"[TerritoryDatabase] Duplicate TerritoryId: {territory.TerritoryId}",
                        this
                    );
                }
            }
        }
#endif
    }
}
