using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class SelectionIndicator : MonoBehaviour
    {
        [SerializeField] private GameObject indicatorVisual;

        private void Awake()
        {
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (indicatorVisual != null)
            {
                indicatorVisual.SetActive(selected);
            }
        }
    }
}