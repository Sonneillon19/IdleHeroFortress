using System;
using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using UnityEngine;

namespace IdleHeroFortress.UI.Framework
{
    /// <summary>
    /// Central UI screen coordinator.
    ///
    /// Buttons and gameplay systems should request screen changes here instead of
    /// activating UI panels directly.
    /// </summary>
    public sealed class ScreenManager : MonoBehaviour
    {
        public static ScreenManager Instance { get; private set; }

        [Header("Screens")]
        [SerializeField] private List<UIScreen> registeredScreens = new();
        [SerializeField] private bool openDefaultOnStart;
        [SerializeField] private string defaultScreenId;

        [Header("Navigation")]
        [SerializeField] private bool keepHistory = true;
        [SerializeField] private bool restoreDefaultOnClose;

        private readonly Dictionary<string, UIScreen> screensById = new();
        private readonly Stack<string> history = new();

        public UIScreen CurrentScreen { get; private set; }
        public event Action<UIScreen> CurrentScreenChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RegisterConfiguredScreens();
        }

        private void Start()
        {
            if (CurrentScreen == null && openDefaultOnStart && !string.IsNullOrWhiteSpace(defaultScreenId))
                OpenScreen(defaultScreenId, false);
        }

        public void RegisterScreen(UIScreen screen)
        {
            if (screen == null)
                return;

            if (string.IsNullOrWhiteSpace(screen.ScreenId))
            {
                Debug.LogWarning($"[ScreenManager] Screen '{screen.name}' has an empty ScreenId.");
                return;
            }

            if (screensById.ContainsKey(screen.ScreenId))
            {
                Debug.LogWarning($"[ScreenManager] Duplicate ScreenId ignored: {screen.ScreenId}");
                return;
            }

            screen.Initialize();
            screensById.Add(screen.ScreenId, screen);
        }

        public bool OpenScreen(string screenId)
        {
            return OpenScreen(screenId, true);
        }

        public bool OpenScreen(string screenId, bool addCurrentToHistory)
        {
            if (string.IsNullOrWhiteSpace(screenId))
            {
                Debug.LogWarning("[ScreenManager] Cannot open an empty screen id.");
                return false;
            }

            if (screenId == "shop" && !ForestStory.ShopUnlocked(SaveManager.Instance?.CurrentSave))
                return false;

            if (!screensById.TryGetValue(screenId, out UIScreen targetScreen) || targetScreen == null)
            {
                Debug.LogWarning($"[ScreenManager] Screen not registered: {screenId}");
                return false;
            }

            if (CurrentScreen == targetScreen)
            {
                CurrentScreen.Refresh();
                return true;
            }

            if (CurrentScreen != null)
            {
                if (keepHistory && addCurrentToHistory)
                    history.Push(CurrentScreen.ScreenId);

                CurrentScreen.Close();
            }

            CurrentScreen = targetScreen;

            if (CurrentScreen.ChangeGameStateOnOpen && GameManager.Instance != null)
                GameManager.Instance.ChangeState(CurrentScreen.TargetGameState);

            CurrentScreen.Open();
            CurrentScreenChanged?.Invoke(CurrentScreen);

            return true;
        }

        public void CloseCurrentScreen()
        {
            if (CurrentScreen == null)
                return;

            if (restoreDefaultOnClose && IsScreenRegistered(defaultScreenId))
            {
                history.Clear();
                if (CurrentScreen.ScreenId != defaultScreenId)
                    OpenScreen(defaultScreenId, false);
                return;
            }

            CurrentScreen.Close();
            CurrentScreen = null;
            CurrentScreenChanged?.Invoke(null);
        }

        public bool Back()
        {
            if (!keepHistory || history.Count == 0)
                return false;

            string previousScreenId = history.Pop();
            return OpenScreen(previousScreenId, false);
        }

        public bool IsScreenRegistered(string screenId)
        {
            return !string.IsNullOrWhiteSpace(screenId) && screensById.ContainsKey(screenId);
        }

        private void RegisterConfiguredScreens()
        {
            screensById.Clear();

            foreach (UIScreen screen in registeredScreens)
            {
                RegisterScreen(screen);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
