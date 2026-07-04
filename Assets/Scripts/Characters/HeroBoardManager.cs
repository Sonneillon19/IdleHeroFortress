using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Characters
{
    /// <summary>
    /// Builds and manages the hero board grid.
    /// </summary>
    public sealed class HeroBoardManager : MonoBehaviour
    {
        [Header("Board Settings")]
        [SerializeField] private int columns = 5;
        [SerializeField] private int rows = 4;
        [SerializeField] private float slotSpacing = 1.25f;

        [Header("Slot Prefab")]
        [SerializeField] private BoardSlot slotPrefab;

        private readonly List<BoardSlot> slots = new();

        public IReadOnlyList<BoardSlot> Slots => slots;
        public bool IsReady => slots.Count > 0;

        private void Awake()
        {
            BuildBoard();
        }

        public void BuildBoard()
        {
            if (slotPrefab == null)
            {
                Debug.LogError("[HeroBoardManager] Slot prefab is missing.");
                return;
            }

            ClearBoard();

            float xOffset = (columns - 1) * slotSpacing * 0.5f;
            float zOffset = (rows - 1) * slotSpacing * 0.5f;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    Vector3 position = new Vector3(
                        column * slotSpacing - xOffset,
                        0f,
                        row * slotSpacing - zOffset
                    );

                    BoardSlot slot = Instantiate(
                        slotPrefab,
                        transform.position + position,
                        Quaternion.identity,
                        transform
                    );

                    slot.name = $"Slot_{column}_{row}";
                    slot.Initialize(column, row);

                    slots.Add(slot);
                }
            }

            Debug.Log($"[HeroBoardManager] Board created: {columns}x{rows}");
        }

        private void ClearBoard()
        {
            slots.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        public BoardSlot GetFirstAvailableSlot()
        {
            foreach (BoardSlot slot in slots)
            {
                if (slot.CanPlaceHero())
                    return slot;
            }

            return null;
        }

        public BoardSlot GetSlot(int column, int row)
        {
            foreach (BoardSlot slot in slots)
            {
                if (slot.Column == column && slot.Row == row)
                    return slot;
            }

            Debug.LogWarning($"[HeroBoardManager] Slot not found at {column}, {row}.");
            return null;
        }

        public void ClearHeroes()
        {
            foreach (BoardSlot slot in slots)
            {
                if (slot == null)
                    continue;

                if (slot.CurrentHero != null)
                    Destroy(slot.CurrentHero);

                slot.ClearSlot();
            }
        }
    }
}
