using IdleHeroFortress.Core;
using UnityEngine;

namespace IdleHeroFortress.UI.Framework
{
    /// <summary>
    /// Base class for every high-level UI screen in the game.
    ///
    /// A UIScreen owns only presentation lifecycle:
    /// initialize, open, close and refresh.
    ///
    /// It must not own gameplay state. Gameplay state belongs to managers.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        [Header("Screen")]
        [SerializeField] private string screenId;
        [SerializeField] private bool hideOnAwake = true;

        [Header("Optional Game State")]
        [SerializeField] private bool changeGameStateOnOpen;
        [SerializeField] private GameState targetGameState = GameState.Gameplay;

        [Header("Optional View References")]
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;

        private bool initialized;

        public virtual string ScreenId => screenId;
        public bool IsOpen { get; private set; }
        public bool ChangeGameStateOnOpen => changeGameStateOnOpen;
        public GameState TargetGameState => targetGameState;

        protected virtual void Awake()
        {
            if (root == null)
                root = gameObject;

            Initialize();

            if (hideOnAwake)
                SetVisible(false);
        }

        public void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            OnInitialize();
        }

        public void Open()
        {
            Initialize();

            if (IsOpen)
            {
                Refresh();
                return;
            }

            IsOpen = true;
            SetVisible(true);
            OnOpen();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            OnClose();
            IsOpen = false;
            SetVisible(false);
        }

        public void Refresh()
        {
            if (!IsOpen)
                return;

            OnRefresh();
        }

        protected virtual void OnInitialize() { }
        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }
        protected virtual void OnRefresh() { }

        private void SetVisible(bool visible)
        {
            if (root != null)
                root.SetActive(visible);

            if (canvasGroup == null)
                return;

            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
    }
}
