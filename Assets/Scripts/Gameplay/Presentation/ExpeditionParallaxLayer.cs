using UnityEngine;

namespace IdleHeroFortress.Gameplay.Presentation
{
    public sealed class ExpeditionParallaxLayer : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float movementMultiplier = 1f;

        public float MovementMultiplier => movementMultiplier;
        public Vector3 LocalPosition => transform.localPosition;

        public void SetLocalPosition(Vector3 position)
        {
            transform.localPosition = position;
        }
    }
}
