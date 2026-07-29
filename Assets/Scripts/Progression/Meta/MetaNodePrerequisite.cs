using System;
using UnityEngine;

namespace IdleHeroFortress.Progression.Meta
{
    [Serializable]
    public sealed class MetaNodePrerequisite
    {
        public TerritoryMetaNodeDefinition RequiredNode;
        [Min(1)] public int RequiredLevel = 1;
    }
}
