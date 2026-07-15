using UnityEngine;

namespace IdleHeroFortress.Combat
{
    /// <summary>
    /// Centralizes distance calculations for the main expedition combat plane.
    ///
    /// The current side-view layout uses:
    /// - Z for horizontal combat progression.
    /// - Y for vertical position.
    /// - X only for visual depth/layer separation.
    ///
    /// Ignoring X keeps visual rows from changing gameplay range.
    /// </summary>
    public static class CombatDistanceUtility
    {
        public static float Distance(Vector3 from, Vector3 to)
        {
            return Mathf.Sqrt(SqrDistance(from, to));
        }

        public static float SqrDistance(Vector3 from, Vector3 to)
        {
            float deltaY = to.y - from.y;
            float deltaZ = to.z - from.z;

            return (deltaY * deltaY) + (deltaZ * deltaZ);
        }

        public static bool IsWithinRange(Vector3 from, Vector3 to, float range)
        {
            float safeRange = Mathf.Max(0f, range);
            return SqrDistance(from, to) <= safeRange * safeRange;
        }
    }
}
