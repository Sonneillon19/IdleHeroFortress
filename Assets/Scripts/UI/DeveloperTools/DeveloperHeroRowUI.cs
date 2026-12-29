using System;
using IdleHeroFortress.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.DeveloperTools
{
    public sealed class DeveloperHeroRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_InputField levelInput;
        [SerializeField] private Button unlockButton;
        [SerializeField] private Button addLevelsButton;
        [SerializeField] private Button setLevelButton;
        [SerializeField] private Button spawnButton;
        private HeroDefinition definition;
        private Action<string, int, HeroDeveloperOperation> callback;

        public void Bind(HeroDefinition hero, Action<string, int, HeroDeveloperOperation> operationCallback)
        {
            definition = hero; callback = operationCallback;
            unlockButton?.onClick.RemoveAllListeners(); addLevelsButton?.onClick.RemoveAllListeners(); setLevelButton?.onClick.RemoveAllListeners(); spawnButton?.onClick.RemoveAllListeners();
            unlockButton?.onClick.AddListener(() => callback?.Invoke(definition.HeroId, 0, HeroDeveloperOperation.Unlock));
            addLevelsButton?.onClick.AddListener(() => callback?.Invoke(definition.HeroId, ReadLevel(), HeroDeveloperOperation.AddLevels));
            setLevelButton?.onClick.AddListener(() => callback?.Invoke(definition.HeroId, ReadLevel(), HeroDeveloperOperation.SetLevel));
            spawnButton?.onClick.AddListener(() => callback?.Invoke(definition.HeroId, 0, HeroDeveloperOperation.Spawn));
            if (levelInput != null && string.IsNullOrWhiteSpace(levelInput.text)) levelInput.text = "10";
            RefreshState();
        }

        public void RefreshState()
        {
            if (definition == null) return;
            bool unlocked = IdleHeroFortress.DeveloperTools.DeveloperToolsService.Instance != null && IdleHeroFortress.DeveloperTools.DeveloperToolsService.Instance.IsHeroUnlocked(definition.HeroId);
            int level = IdleHeroFortress.DeveloperTools.DeveloperToolsService.Instance != null ? IdleHeroFortress.DeveloperTools.DeveloperToolsService.Instance.GetHeroLevel(definition.HeroId) : 1;
            if (nameText != null) nameText.text = $"{definition.HeroName}\n<size=70%>{definition.HeroId} · {definition.CurrentRarity}</size>";
            if (stateText != null) stateText.text = unlocked ? $"UNLOCKED · Lv.{level:N0}" : "LOCKED";
            if (unlockButton != null) unlockButton.interactable = !unlocked;
            if (addLevelsButton != null) addLevelsButton.interactable = unlocked;
            if (setLevelButton != null) setLevelButton.interactable = unlocked;
        }

        private int ReadLevel() => levelInput != null && int.TryParse(levelInput.text, out int value) ? Mathf.Max(1, value) : 1;
    }

    public enum HeroDeveloperOperation { Unlock, AddLevels, SetLevel, Spawn }
}
