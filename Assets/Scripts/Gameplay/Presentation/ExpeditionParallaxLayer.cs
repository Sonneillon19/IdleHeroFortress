using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Presentation
{
    public enum ExpeditionParallaxLoopMode
    {
        Disabled = 0,
        TextureOffset = 1,
        TiledSegments = 2,
        RecycleChildren = 3
    }

    /// <summary>
    /// Applies expedition travel without moving a finite parent object until its
    /// physical edge becomes visible. Each layer chooses an appropriate strategy:
    /// UV scrolling for distant backgrounds, tiled segment recycling for ground,
    /// or authored child recycling for props.
    /// </summary>
    public sealed class ExpeditionParallaxLayer : MonoBehaviour
    {
        private const float MinimumDistance = 0.0001f;
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");

        [Header("Movement")]
        [SerializeField, Min(0f)] private float movementMultiplier = 1f;

        [Header("Loop Strategy")]
        [SerializeField] private ExpeditionParallaxLoopMode loopMode;
        [SerializeField, Min(0.01f)] private float loopDistance = 20f;

        [Header("Tiled Segments")]
        [Tooltip("When Tiled Segments has only one authored child, runtime copies are created automatically.")]
        [SerializeField] private bool autoDuplicateSingleSegment = true;
        [SerializeField, Range(2, 6)] private int minimumSegmentCount = 3;

        [Header("Texture Offset")]
        [Tooltip("Renderers left empty are discovered on this object and its children.")]
        [SerializeField] private Renderer[] textureRenderers;
        [SerializeField] private Vector2 textureScrollDirection = new(1f, 0f);

        [Header("Runtime Debug (Read Only)")]
        [SerializeField] private float currentTravelOffset;
        [SerializeField] private float effectiveTravelOffset;
        [SerializeField] private float wrappedTravelOffset;
        [SerializeField] private int runtimeElementCount;

        private readonly List<Transform> runtimeElements = new();
        private readonly List<Vector3> authoredPositions = new();
        private readonly List<float> authoredProjections = new();
        private readonly List<RendererTextureState> rendererStates = new();

        private Vector3 cachedDirection = Vector3.back;
        private float projectionMinimum;
        private float recycleCycleDistance;
        private bool initialized;

        public float MovementMultiplier => movementMultiplier;
        public ExpeditionParallaxLoopMode LoopMode => loopMode;
        public float LoopDistance => loopDistance;

        private void Awake()
        {
            Initialize(Vector3.back);
        }

        private void OnValidate()
        {
            movementMultiplier = Mathf.Max(0f, movementMultiplier);
            loopDistance = Mathf.Max(0.01f, loopDistance);
            minimumSegmentCount = Mathf.Clamp(minimumSegmentCount, 2, 6);

            if (textureScrollDirection.sqrMagnitude <= MinimumDistance)
                textureScrollDirection = Vector2.right;
            else
                textureScrollDirection.Normalize();
        }

        public void Initialize(Vector3 localTravelDirection, bool forceRecapture = false)
        {
            Vector3 normalizedDirection = NormalizeDirection(localTravelDirection);

            if (initialized && !forceRecapture &&
                Vector3.Dot(cachedDirection, normalizedDirection) > 0.9999f)
            {
                return;
            }

            cachedDirection = normalizedDirection;
            ClearRuntimeCache();

            switch (loopMode)
            {
                case ExpeditionParallaxLoopMode.TextureOffset:
                    InitializeTextureRenderers();
                    break;

                case ExpeditionParallaxLoopMode.TiledSegments:
                    InitializeTiledSegments();
                    break;

                case ExpeditionParallaxLoopMode.RecycleChildren:
                    InitializeRecycleChildren();
                    break;
            }

            runtimeElementCount = runtimeElements.Count;
            initialized = true;
        }

        public void ApplyTravelOffset(float totalTravelOffset, Vector3 localTravelDirection)
        {
            Initialize(localTravelDirection);

            currentTravelOffset = totalTravelOffset;
            effectiveTravelOffset = totalTravelOffset * movementMultiplier;

            switch (loopMode)
            {
                case ExpeditionParallaxLoopMode.TextureOffset:
                    ApplyTextureOffset(effectiveTravelOffset);
                    break;

                case ExpeditionParallaxLoopMode.TiledSegments:
                case ExpeditionParallaxLoopMode.RecycleChildren:
                    ApplyChildRecycling(effectiveTravelOffset);
                    break;
            }
        }

        public void ResetToOrigin()
        {
            currentTravelOffset = 0f;
            effectiveTravelOffset = 0f;
            wrappedTravelOffset = 0f;

            if (!initialized)
                return;

            for (int i = 0; i < runtimeElements.Count && i < authoredPositions.Count; i++)
            {
                if (runtimeElements[i] != null)
                    runtimeElements[i].localPosition = authoredPositions[i];
            }

            ApplyTextureOffset(0f);
        }

        private void InitializeTiledSegments()
        {
            List<Transform> directChildren = GetDirectChildren();
            if (directChildren.Count == 0)
            {
                Debug.LogWarning(
                    $"[ExpeditionParallaxLayer] '{name}' uses TiledSegments but has no visual child.",
                    this);
                return;
            }

            Transform template = directChildren[0];

            if (directChildren.Count == 1 && autoDuplicateSingleSegment)
            {
                int desiredCount = Mathf.Max(2, minimumSegmentCount);
                float centerOffset = (desiredCount - 1) * 0.5f;

                template.localPosition -= cachedDirection * loopDistance * centerOffset;
                directChildren[0] = template;

                for (int i = 1; i < desiredCount; i++)
                {
                    Transform clone = Instantiate(template.gameObject, transform).transform;
                    clone.name = $"{template.name}_Runtime_{i:00}";
                    clone.localPosition = template.localPosition + cachedDirection * loopDistance * i;
                    directChildren.Add(clone);
                }
            }

            CaptureChildren(directChildren);
            recycleCycleDistance = loopDistance * runtimeElements.Count;
            projectionMinimum = FindMinimumProjection(authoredProjections);
        }

        private void InitializeRecycleChildren()
        {
            List<Transform> directChildren = GetDirectChildren();
            if (directChildren.Count == 0)
            {
                Debug.LogWarning(
                    $"[ExpeditionParallaxLayer] '{name}' uses RecycleChildren but has no children.",
                    this);
                return;
            }

            CaptureChildren(directChildren);
            recycleCycleDistance = loopDistance;
            projectionMinimum = FindMinimumProjection(authoredProjections);
        }

        private void CaptureChildren(List<Transform> children)
        {
            for (int i = 0; i < children.Count; i++)
            {
                Transform child = children[i];
                if (child == null)
                    continue;

                runtimeElements.Add(child);
                authoredPositions.Add(child.localPosition);
                authoredProjections.Add(Vector3.Dot(child.localPosition, cachedDirection));
            }
        }

        private void ApplyChildRecycling(float travel)
        {
            if (runtimeElements.Count == 0 || recycleCycleDistance <= MinimumDistance)
                return;

            wrappedTravelOffset = Mathf.Repeat(travel, recycleCycleDistance);

            for (int i = 0; i < runtimeElements.Count; i++)
            {
                Transform element = runtimeElements[i];
                if (element == null)
                    continue;

                Vector3 authored = authoredPositions[i];
                float authoredProjection = authoredProjections[i];
                float movedProjection = authoredProjection + travel;
                float wrappedProjection =
                    Mathf.Repeat(movedProjection - projectionMinimum, recycleCycleDistance) +
                    projectionMinimum;

                Vector3 perpendicular = authored - cachedDirection * authoredProjection;
                element.localPosition = perpendicular + cachedDirection * wrappedProjection;
            }
        }

        private void InitializeTextureRenderers()
        {
            Renderer[] renderers = textureRenderers;
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || renderer.sharedMaterial == null)
                    continue;

                Material material = renderer.sharedMaterial;
                Vector4 baseSt = material.HasProperty(BaseMapStId)
                    ? material.GetVector(BaseMapStId)
                    : new Vector4(1f, 1f, 0f, 0f);
                Vector4 mainSt = material.HasProperty(MainTexStId)
                    ? material.GetVector(MainTexStId)
                    : baseSt;

                rendererStates.Add(new RendererTextureState(renderer, baseSt, mainSt));
            }
        }

        private void ApplyTextureOffset(float travel)
        {
            if (rendererStates.Count == 0)
                return;

            float normalizedTravel = loopDistance > MinimumDistance
                ? travel / loopDistance
                : travel;
            float repeatedTravel = Mathf.Repeat(normalizedTravel, 1f);
            wrappedTravelOffset = repeatedTravel;
            Vector2 offset = textureScrollDirection * repeatedTravel;

            for (int i = 0; i < rendererStates.Count; i++)
            {
                RendererTextureState state = rendererStates[i];
                if (state.Renderer == null)
                    continue;

                MaterialPropertyBlock block = new();
                state.Renderer.GetPropertyBlock(block);

                Vector4 baseSt = state.BaseMapSt;
                baseSt.z = state.BaseMapSt.z + offset.x;
                baseSt.w = state.BaseMapSt.w + offset.y;
                block.SetVector(BaseMapStId, baseSt);

                Vector4 mainSt = state.MainTexSt;
                mainSt.z = state.MainTexSt.z + offset.x;
                mainSt.w = state.MainTexSt.w + offset.y;
                block.SetVector(MainTexStId, mainSt);

                state.Renderer.SetPropertyBlock(block);
            }
        }

        private List<Transform> GetDirectChildren()
        {
            List<Transform> children = new(transform.childCount);
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child != null)
                    children.Add(child);
            }

            return children;
        }

        private void ClearRuntimeCache()
        {
            runtimeElements.Clear();
            authoredPositions.Clear();
            authoredProjections.Clear();
            rendererStates.Clear();
            projectionMinimum = 0f;
            recycleCycleDistance = 0f;
            runtimeElementCount = 0;
        }

        private static float FindMinimumProjection(List<float> projections)
        {
            if (projections.Count == 0)
                return 0f;

            float minimum = projections[0];
            for (int i = 1; i < projections.Count; i++)
                minimum = Mathf.Min(minimum, projections[i]);

            return minimum;
        }

        private static Vector3 NormalizeDirection(Vector3 direction)
        {
            return direction.sqrMagnitude <= MinimumDistance
                ? Vector3.back
                : direction.normalized;
        }

        private readonly struct RendererTextureState
        {
            public RendererTextureState(Renderer renderer, Vector4 baseMapSt, Vector4 mainTexSt)
            {
                Renderer = renderer;
                BaseMapSt = baseMapSt;
                MainTexSt = mainTexSt;
            }

            public Renderer Renderer { get; }
            public Vector4 BaseMapSt { get; }
            public Vector4 MainTexSt { get; }
        }
    }
}
