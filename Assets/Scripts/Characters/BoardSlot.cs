using UnityEngine;

namespace IdleHeroFortress.Characters
{
    /// <summary>
    /// Represents a single slot in the hero board.
    /// </summary>
    public sealed class BoardSlot : MonoBehaviour
    {
        [Header("Slot Coordinates")]
        [SerializeField] private int column;
        [SerializeField] private int row;

        [Header("State")]
        [SerializeField] private bool isOccupied;

        public int Column => column;
        public int Row => row;
        public bool IsFrontRow => row == 3;
        public bool IsMiddleRow => row > 0 && row < 3;
        public bool IsBackRow => row == 0;
        public int FormationPriority => row;
        public bool IsOccupied => isOccupied;
        public GameObject CurrentHero { get; private set; }

        public void Initialize(int columnIndex, int rowIndex)
        {
            column = columnIndex;
            row = rowIndex;
            isOccupied = false;
            CurrentHero = null;
        }

        public bool CanPlaceHero()
        {
            return !isOccupied && CurrentHero == null;
        }

        public void PlaceHero(GameObject hero)
        {
            if (hero == null || !CanPlaceHero())
                return;

            CurrentHero = hero;
            isOccupied = true;

            hero.transform.position = transform.position;
            hero.transform.SetParent(transform);
        }

        public void ClearSlot()
        {
            CurrentHero = null;
            isOccupied = false;
        }
    }
}