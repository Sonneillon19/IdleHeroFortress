using System;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Offline;
using IdleHeroFortress.Progression.Territories;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI.Framework
{
    internal sealed class DungeonShortcut : CombatShortcut
    {
        private const int DustReward = 30;
        internal DungeonShortcut(Transform parent, TMP_Text template, Sprite frame)
            : base(parent, template, frame, "Mazmorra", 116, "Combatir") { }

        protected override void OnOpen()
        {
            var save = SaveManager.Instance?.CurrentSave;
            long remaining = (save?.DungeonReadyAtUtcTicks ?? 0) - DateTime.UtcNow.Ticks;
            action.interactable = save != null && remaining <= 0;
            info.text = remaining > 0
                ? $"Mazmorra\nDisponible en {TimeSpan.FromTicks(remaining):hh\\:mm\\:ss}"
                : $"Mazmorra del bosque\nDuelo simulado contra el último jefe alcanzado.\n+{DustReward} polvo de forja · 24 h tras vencer";
        }

        protected override void PerformAction()
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save == null || save.DungeonReadyAtUtcTicks > DateTime.UtcNow.Ticks) return;
            var territory = TerritoryManager.Instance;
            bool won = OfflineExpeditionSimulator.TryDungeon(save, territory?.ActiveTerritory, territory?.ActiveProgress,
                UnityEngine.Object.FindAnyObjectByType<HeroSpawner>(), UnityEngine.Object.FindAnyObjectByType<EnemySpawner>(), out string result);
            info.text = result;
            if (!won) return;
            int previous = save.GetResourceAmount(ResourceType.ForgeDust);
            int updated = (int)Math.Min(int.MaxValue, (long)previous + DustReward);
            long oldTime = save.DungeonReadyAtUtcTicks;
            save.SetResourceAmount(ResourceType.ForgeDust, updated);
            save.DungeonReadyAtUtcTicks = DateTime.UtcNow.AddHours(24).Ticks;
            if (!manager.TrySave())
            {
                save.SetResourceAmount(ResourceType.ForgeDust, previous);
                save.DungeonReadyAtUtcTicks = oldTime;
                info.text = "No se pudo guardar. Inténtalo de nuevo.";
                return;
            }
            ResourceSystem.Instance?.PublishResourceChanged(ResourceType.ForgeDust, previous, updated);
            action.interactable = false;
            info.text += $"\n+{updated - previous} polvo de forja";
        }
    }
}
