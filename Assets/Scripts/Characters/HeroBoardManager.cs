using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    /// <summary>
    /// Procedurally builds the expedition hero deployment area.
    /// The board supports up to 20 heroes without hand-authored slot transforms.
    /// </summary>
    public sealed class HeroBoardManager : MonoBehaviour
    {
        [Header("Grid")]
        [Min(1)] [SerializeField] private int columns = 5;
        [Min(1)] [SerializeField] private int rows = 4;

        [Header("Local Deployment Area")]
        [Tooltip("Depth range, viewed as rows with the current side-view camera.")]
        [SerializeField] private Vector2 localXRange = new(-1.5f, 1.5f);
        [Tooltip("Horizontal combat range for heroes.")]
        [SerializeField] private Vector2 localZRange = new(-5f, -2f);
        [SerializeField] private float localY = 0f;
        [SerializeField] private bool reverseRows;
        [SerializeField] private bool reverseColumns;

        [Header("Slot Prefab")]
        [SerializeField] private BoardSlot slotPrefab;
        [SerializeField] private bool showSlotVisuals = true;

        private readonly List<BoardSlot> slots = new();

        public IReadOnlyList<BoardSlot> Slots => slots;
        public bool IsReady => slots.Count == Capacity;
        public int Capacity => Mathf.Max(1, columns) * Mathf.Max(1, rows);

        private void Awake() => BuildBoard();

        public void BuildBoard()
        {
            if (slotPrefab == null)
            {
                Debug.LogError("[HeroBoardManager] Slot prefab is missing.", this);
                return;
            }

            ClearBoard();

            int safeColumns = Mathf.Max(1, columns);
            int safeRows = Mathf.Max(1, rows);

            for (int row = 0; row < safeRows; row++)
            {
                for (int column = 0; column < safeColumns; column++)
                {
                    int visualColumn = reverseColumns ? safeColumns - 1 - column : column;
                    int visualRow = reverseRows ? safeRows - 1 - row : row;

                    float columnT = safeColumns == 1 ? 0.5f : visualColumn / (float)(safeColumns - 1);
                    float rowT = safeRows == 1 ? 0.5f : visualRow / (float)(safeRows - 1);

                    Vector3 localPosition = new(
                        Mathf.Lerp(localXRange.x, localXRange.y, rowT),
                        localY,
                        Mathf.Lerp(localZRange.x, localZRange.y, columnT));

                    BoardSlot slot = Instantiate(slotPrefab, transform);
                    slot.transform.localPosition = localPosition;
                    slot.transform.localRotation = Quaternion.identity;
                    slot.name = $"HeroSlot_{column}_{row}";
                    slot.Initialize(column, row);
                    if (!showSlotVisuals)
                    {
                        foreach (Renderer renderer in slot.GetComponentsInChildren<Renderer>(true))
                            renderer.enabled = false;
                    }
                    slots.Add(slot);
                }
            }

            Debug.Log($"[HeroBoardManager] Expedition board created: {safeColumns}x{safeRows} ({Capacity} heroes).", this);
        }

        public BoardSlot GetFirstAvailableSlot()
        {
            foreach (BoardSlot slot in slots)
                if (slot != null && slot.CanPlaceHero())
                    return slot;

            return null;
        }

        public BoardSlot GetSlot(int column, int row)
        {
            foreach (BoardSlot slot in slots)
                if (slot != null && slot.Column == column && slot.Row == row)
                    return slot;

            return null;
        }

        public BoardSlot GetSlotByDeploymentIndex(int index)
        {
            return index >= 0 && index < slots.Count ? slots[index] : null;
        }

        public void ClearHeroes()
        {
            foreach (BoardSlot slot in slots)
            {
                if (slot == null)
                    continue;

                if (slot.CurrentHero != null)
                {
                    slot.CurrentHero.SetActive(false);
                    Destroy(slot.CurrentHero);
                }

                slot.ClearSlot();
            }
        }

        private void ClearBoard()
        {
            slots.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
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
