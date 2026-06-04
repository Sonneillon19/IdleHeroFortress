using UnityEngine;

namespace IdleHeroFortress.Characters
{
    public sealed class HeroVisualController : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;

        public void ApplyDefinition(HeroDefinition definition)
        {
            if (definition == null)
                return;

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer == null)
                return;

            if (definition.HeroMaterial != null)
            {
                targetRenderer.material = definition.HeroMaterial;
            }
        }
    }
}