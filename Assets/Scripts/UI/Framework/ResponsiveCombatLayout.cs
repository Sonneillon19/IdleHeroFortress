using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    [DefaultExecutionOrder(-9000)]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public sealed class ResponsiveCombatLayout : MonoBehaviour
    {
        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;
        internal const float CombatHeight = ReferenceHeight * 0.37f;

        [SerializeField] private Camera combatCamera;
        [SerializeField] private RectTransform screenLayer;
        [SerializeField] private BottomNavigationUI bottomNavigation;

        private Canvas canvas;
        private CanvasScaler scaler;
        private RectTransform content;
        private readonly RectTransform[] margins = new RectTransform[4];
        private Vector3 referenceCameraPosition;
        private float referenceCameraSize;
        private Vector2Int lastResolution;
        private Rect lastSafeArea;

        public static Transform ContentParent(Canvas rootCanvas)
        {
            var layout = rootCanvas.GetComponent<ResponsiveCombatLayout>();
            return layout != null && layout.content != null ? layout.content : rootCanvas.transform;
        }

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            scaler = GetComponent<CanvasScaler>();

            content = new GameObject("SafeContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.gameObject.layer = gameObject.layer;
            content.SetParent(transform, false);
            while (transform.GetChild(0) != content)
                transform.GetChild(0).SetParent(content, false);

            for (int i = 0; i < margins.Length; i++)
            {
                var image = new GameObject("ScreenMargin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.gameObject.layer = gameObject.layer;
                image.transform.SetParent(transform, false);
                image.transform.SetSiblingIndex(i);
                image.color = new Color32(19, 34, 46, 255);
                margins[i] = image.rectTransform;
            }

            if (combatCamera != null)
            {
                referenceCameraPosition = combatCamera.transform.position;
                referenceCameraSize = combatCamera.orthographicSize;
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            Refresh();
        }

        private void Update()
        {
            if (lastResolution.x != Screen.width || lastResolution.y != Screen.height || lastSafeArea != Screen.safeArea)
                Refresh();
        }

        private void Refresh()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
                return;

            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                safe = new Rect(0, 0, width, height);

            lastResolution = new Vector2Int(width, height);
            lastSafeArea = Screen.safeArea;

            // Preserve the full portrait UI on wide displays and use the extra
            // vertical space on tall phones for the menus.
            float fittedWidth = Mathf.Min(safe.width, safe.height * ReferenceWidth / ReferenceHeight);
            float scale = fittedWidth / ReferenceWidth;
            float logicalHeight = safe.height / scale;
            Rect fitted = new Rect(safe.center.x - fittedWidth * 0.5f, safe.yMin, fittedWidth, safe.height);
            Vector2 min = new Vector2(fitted.xMin / width, fitted.yMin / height);
            Vector2 max = new Vector2(fitted.xMax / width, fitted.yMax / height);

            scaler.scaleFactor = scale;
            canvas.scaleFactor = scale;
            SetBounds(content, min, max);
            SetBounds(margins[0], Vector2.zero, new Vector2(min.x, 1f));
            SetBounds(margins[1], new Vector2(max.x, 0f), Vector2.one);
            SetBounds(margins[2], new Vector2(min.x, 0f), new Vector2(max.x, min.y));
            SetBounds(margins[3], new Vector2(min.x, max.y), new Vector2(max.x, 1f));

            if (screenLayer != null)
            {
                float menuTop = 1f - CombatHeight / logicalHeight;
                foreach (RectTransform screen in screenLayer)
                {
                    // ScreenLayer contains both bottom menus and full-screen tools.
                    if (screen.anchorMin.y == 0f && screen.anchorMax.y < 1f)
                    {
                        Vector2 anchor = screen.anchorMax;
                        anchor.y = menuTop;
                        screen.anchorMax = anchor;
                        if (bottomNavigation != null)
                        {
                            Vector2 offset = screen.offsetMin;
                            offset.y = bottomNavigation.ReservedHeight;
                            screen.offsetMin = offset;
                        }
                    }
                }
            }

            if (combatCamera != null && combatCamera.orthographic)
            {
                combatCamera.rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                combatCamera.aspect = fitted.width / fitted.height;
                float cameraSize = referenceCameraSize * logicalHeight / ReferenceHeight;
                combatCamera.orthographicSize = cameraSize;
                combatCamera.transform.position = referenceCameraPosition
                    - combatCamera.transform.up * (cameraSize - referenceCameraSize);
            }
        }

        private static void SetBounds(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
