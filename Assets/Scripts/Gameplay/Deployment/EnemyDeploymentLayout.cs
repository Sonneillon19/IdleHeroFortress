using UnityEngine;

namespace IdleHeroFortress.Gameplay.Deployment
{
    /// <summary>Calculates deterministic positions inside the enemy expedition area.</summary>
    public sealed class EnemyDeploymentLayout : MonoBehaviour
    {
        [Header("Normal Enemy Grid")]
        [Min(1)] [SerializeField] private int columns = 5;
        [Min(1)] [SerializeField] private int rows = 4;
        [SerializeField] private Vector2 localXRange = new(-1.5f, 1.5f);
        [SerializeField] private Vector2 localZRange = new(0f, 4f);
        [SerializeField] private float localY;

        [Header("Boss")]
        [SerializeField] private Vector3 bossLocalPosition = new(0f, 0f, 2f);

        public int Capacity => Mathf.Max(1, columns) * Mathf.Max(1, rows);

        public Vector3 GetWorldPosition(int index, int total, bool isBoss)
        {
            if (isBoss)
                return transform.TransformPoint(bossLocalPosition);

            int safeTotal = Mathf.Clamp(total, 1, Capacity);
            int safeColumns = Mathf.Min(Mathf.Max(1, columns), safeTotal);
            int usedRows = Mathf.CeilToInt(safeTotal / (float)safeColumns);
            int column = index % safeColumns;
            int row = index / safeColumns;

            float columnT = safeColumns == 1 ? 0.5f : column / (float)(safeColumns - 1);
            float rowT = usedRows == 1 ? 0.5f : row / (float)(usedRows - 1);

            Vector3 local = new(
                Mathf.Lerp(localXRange.x, localXRange.y, rowT),
                localY,
                Mathf.Lerp(localZRange.x, localZRange.y, columnT));

            return transform.TransformPoint(local);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            if (localXRange.x > localXRange.y)
                (localXRange.x, localXRange.y) = (localXRange.y, localXRange.x);
            if (localZRange.x > localZRange.y)
                (localZRange.x, localZRange.y) = (localZRange.y, localZRange.x);
        }
#endif
    }
}
