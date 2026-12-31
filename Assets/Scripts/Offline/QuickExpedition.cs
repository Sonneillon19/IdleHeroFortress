using System;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Formatting;
using UnityEngine;

namespace IdleHeroFortress.Offline
{
    internal static class QuickExpedition
    {
        internal const float PlayerHours = 8f;
        private static readonly TimeSpan Cooldown = TimeSpan.FromHours(24);

        internal sealed class Preview
        {
            public SaveData Source;
            public string Inputs;
            public string TerritoryId;
            public string TerritoryName;
            public int StartingWave;
            public float Hours;
            public TerritoryProgressData Progress;
            public ForestChapter Chapter;
            public OfflineProgressData Report;
            public OfflineExpeditionSummary Expedition => Report.Expeditions.Count == 0 ? null : Report.Expeditions[0];
            public bool HasVictories => Expedition != null && (Expedition.WavesCleared > 0 || Expedition.FarmVictories > 0);
            public BossStall Stall;
            public double SimulatedSeconds;
        }

        internal static TimeSpan Remaining(SaveData save)
        {
            long ready = save?.QuickExpeditionReadyAtUtcTicks ?? 0L;
            return TimeSpan.FromTicks(Math.Max(0L, ready - DateTime.UtcNow.Ticks));
        }

        internal static bool TryPreview(float hours, out Preview preview, out string error)
        {
            preview = null;
            TerritoryManager manager = TerritoryManager.Instance;
            TerritoryDefinition territory = manager?.ActiveTerritory;
            SaveData current = SaveManager.Instance?.CurrentSave;
            TerritoryProgressData original = manager?.ActiveProgress;
            if (current == null || original == null)
                return Fail("La partida todavía no está lista.", out error);
            if (!OfflineExpeditionSimulator.CanExplore(territory, original))
                return Fail("El territorio activo todavía no está disponible.", out error);

            HeroSpawner heroes = UnityEngine.Object.FindAnyObjectByType<HeroSpawner>();
            EnemySpawner enemies = UnityEngine.Object.FindAnyObjectByType<EnemySpawner>();
            if (heroes == null || heroes.Database == null || heroes.Board == null || !heroes.Board.IsReady ||
                enemies == null || !enemies.SupportsOfflineSimulation)
                return Fail("La escena de combate todavía no está lista para simular.", out error);

            SaveData snapshot = current.CreateSnapshot();
            TerritoryProgressData progress = snapshot.GetTerritoryProgress(territory.TerritoryId);
            if (progress == null)
                return Fail($"La partida no tiene progreso guardado para {territory.DisplayName}.", out error);
            if (snapshot.Army.SelectedHeroIds.Count == 0)
                return Fail("Añade al menos un héroe al ejército.", out error);
            if (ForestStory.WaitingForPlayer(snapshot.ForestChapter))
                return Fail("Completa el encuentro del bosque antes de explorar.", out error);

            preview = new Preview
            {
                Source = current,
                Inputs = CaptureInputs(current, original),
                TerritoryId = territory.TerritoryId,
                TerritoryName = string.IsNullOrWhiteSpace(territory.DisplayName) ? territory.TerritoryId : territory.DisplayName,
                StartingWave = progress.CurrentWave,
                Hours = hours,
                Progress = progress,
                Report = new OfflineProgressData()
            };
            double start = snapshot.Balance.Current.Seconds;
            new OfflineExpeditionSimulator().Simulate(snapshot, territory, progress, heroes, enemies,
                hours * 3600f, preview.Report, quick: true);
            preview.SimulatedSeconds = snapshot.Balance.Current.Seconds - start;
            preview.Chapter = snapshot.ForestChapter;
            if (!(current.Balance.Current.Stall?.BossWave > 0))
                preview.Stall = snapshot.Balance.Current.Stall;
            error = null;
            return true;
        }

        internal static bool TryApply(Preview preview, out string error)
        {
            SaveManager saveManager = SaveManager.Instance;
            SaveData live = saveManager?.CurrentSave;
            TerritoryManager manager = TerritoryManager.Instance;
            TerritoryProgressData liveProgress = manager?.ActiveProgress;
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            EnemySpawner enemies = UnityEngine.Object.FindAnyObjectByType<EnemySpawner>();
            if (live == null || liveProgress == null || runtime == null || enemies == null ||
                runtime.IsTransitioning || enemies.IsDeveloperSandboxActive ||
                UnityEngine.Object.FindAnyObjectByType<WaveManager>() == null)
                return Fail("La expedición no está lista. Vuelve a intentarlo.", out error);
            if (Remaining(live) > TimeSpan.Zero)
                return Fail("Exploración rápida sigue en recarga.", out error);
            if (preview == null || !ReferenceEquals(live, preview.Source) ||
                manager.ActiveTerritory?.TerritoryId != preview.TerritoryId ||
                !string.Equals(preview.Inputs, CaptureInputs(live, liveProgress), StringComparison.Ordinal))
                return Fail("La expedición o la formación cambió. Vuelve a calcular la vista previa.", out error);
            if (!preview.HasVictories)
                return Fail("La formación no ganó ningún combate. La recarga sigue disponible.", out error);

            SaveData candidate = live.CreateSnapshot();
            TerritoryProgressData candidateProgress = candidate.GetTerritoryProgress(preview.TerritoryId);
            if (candidateProgress == null)
                return Fail("El progreso guardado del territorio no está disponible.", out error);

            CopyWaveState(preview.Progress, candidateProgress);
            candidate.ForestChapter = preview.Chapter;
            foreach (var id in preview.Expedition.RecruitedHeroes)
                candidate.RecruitStoryHero(id);
            foreach (var item in preview.Expedition.FirstVictoryEquipment)
                if (!candidate.AddFirstVictoryEquipment(item))
                    return Fail("La recompensa ya se obtuvo. Vuelve a calcular la vista previa.", out error);
            MirrorWaveState(candidate, candidateProgress);
            candidate.QuickExpeditionReadyAtUtcTicks = DateTime.UtcNow.Add(Cooldown).Ticks;
            candidate.Balance.Current.Seconds += preview.SimulatedSeconds;
            if (preview.Stall?.BossWave > 0 && !(candidate.Balance.Current.Stall?.BossWave > 0))
            {
                candidate.Balance.Current.Stall = preview.Stall;
                if (!(candidate.Balance.FirstStall?.BossWave > 0))
                    candidate.Balance.FirstStall = preview.Stall;
            }
            var balances = new Dictionary<ResourceType, (long Previous, long Updated)>();
            foreach (var entry in preview.Report.Rewards)
            {
                ResourceType type = entry.ResourceType;
                long previous = candidate.GetResourceAmount(type);
                long updated = candidate.CreditResource(type, entry.GrossAmount, out long lost);
                candidate.Balance.Current.QuickLost += lost;
                balances[type] = (previous, updated);
            }

            if (!saveManager.TrySaveSnapshot(candidate))
                return Fail("No se pudo guardar la exploración. Puedes volver a intentarlo.", out error);

            CopyWaveState(candidateProgress, liveProgress);
            live.ForestChapter = candidate.ForestChapter;
            foreach (var id in preview.Expedition.RecruitedHeroes)
                live.RecruitStoryHero(id);
            foreach (var item in preview.Expedition.FirstVictoryEquipment)
                live.AddFirstVictoryEquipment(item);
            if (preview.Expedition.RecruitedHeroes.Count > 0)
                Army.ArmyManager.Instance?.RefreshFromSave("StoryRecruit");
            MirrorWaveState(live, liveProgress);
            live.QuickExpeditionReadyAtUtcTicks = candidate.QuickExpeditionReadyAtUtcTicks;
            live.Balance = candidate.Balance;
            foreach (var balance in balances)
                live.SetResourceAmount(balance.Key, balance.Value.Updated);

            runtime.RestartActiveTerritory("Exploración rápida aplicada.");
            manager.PersistActiveProgress(false);
            foreach (var item in preview.Expedition.FirstVictoryEquipment)
                EventBus.Publish(new InventoryChangedEvent(item.InstanceId, "QuickExpedition", live.Equipment.Inventory.Count));
            foreach (var balance in balances)
                ResourceSystem.Instance?.PublishResourceChanged(balance.Key, balance.Value.Previous, balance.Value.Updated);

            error = null;
            return true;
        }

        internal static string Describe(Preview preview, bool applied = false)
        {
            var lines = new List<string>
            {
                $"<b>{preview.TerritoryName} · {preview.Hours:0.##} h simuladas</b>",
                $"Oleada {preview.StartingWave:N0} → {preview.Progress.CurrentWave:N0}",
                $"Oleadas superadas: {preview.Expedition?.WavesCleared ?? 0:N0} · Farmeo: {preview.Expedition?.FarmVictories ?? 0:N0}",
                preview.Expedition?.HighestClearedWave > 0
                    ? $"Mayor oleada vencida: {preview.Expedition.HighestClearedWave:N0}"
                    : "Sin oleadas vencidas."
            };
            if (preview.Expedition?.RecruitedHeroes?.Count > 0)
                lines.Add(preview.Expedition.RecruitSummary());
            if (preview.Expedition?.FirstVictoryEquipment?.Count > 0)
                lines.Add(preview.Expedition.EquipmentSummary());
            if (ForestStory.WaitingForPlayer(preview.Chapter))
                lines.Add("La expedición se detiene para continuar la historia del bosque.");
            else if (preview.Progress.RequiresManualRetry)
                lines.Add($"Farmeo: {preview.Progress.FarmWave:N0} · Continuar exploración en la oleada {preview.Progress.PendingRetryWave:N0}");
            else if (preview.Progress.IsFarming)
                lines.Add($"Jefe pendiente: {preview.Progress.BlockedBossWave:N0} · Farmeo: {preview.Progress.FarmWave:N0}");

            lines.Add(string.Empty);
            lines.Add(applied ? "<b>Recursos recibidos</b>" : "<b>Recursos previstos</b>");
            if (preview.Report.Rewards.Count == 0)
                lines.Add("Sin recursos.");
            else
                lines.Add(string.Join(" · ", preview.Report.Rewards.ConvertAll(entry =>
                    $"+{ResourceAmountFormatter.FormatAmount(entry.GrossAmount)} {ResourceName(entry.ResourceType)}")));
            return string.Join("\n", lines);
        }

        private static string ResourceName(ResourceType type) => type switch
        {
            ResourceType.Gold => "oro",
            ResourceType.Wood => "madera",
            ResourceType.Stone => "piedra",
            ResourceType.Food => "comida",
            ResourceType.Crystal => "cristal",
            ResourceType.ForgeDust => "Polvo de Forja",
            _ => type.ToString()
        };

        private static string CaptureInputs(SaveData save, TerritoryProgressData progress) =>
            JsonUtility.ToJson(new SaveData
            {
                Army = save.Army,
                UnlockedHeroes = save.UnlockedHeroes,
                ForestChapter = save.ForestChapter,
                HeroProgress = save.HeroProgress,
                Equipment = save.Equipment,
                ProgressFlags = save.ProgressFlags,
                TerritoryProgress = new List<TerritoryProgressData> { progress }
            });

        private static void CopyWaveState(TerritoryProgressData from, TerritoryProgressData to)
        {
            to.CurrentWave = from.CurrentWave;
            to.HighestWaveReached = from.HighestWaveReached;
            to.HighestWaveThisPrestigeCycle = from.HighestWaveThisPrestigeCycle;
            to.IsFarming = from.IsFarming;
            to.FarmWave = from.FarmWave;
            to.BlockedBossWave = from.BlockedBossWave;
            to.PendingRetryWave = from.PendingRetryWave;
            to.BossRetryCount = from.BossRetryCount;
            to.FarmVictoriesSinceBossFailure = from.FarmVictoriesSinceBossFailure;
        }

        private static void MirrorWaveState(SaveData save, TerritoryProgressData progress)
        {
            save.CombatProgress.SetCurrentWave(progress.CurrentWave);
            save.CombatProgress.BestWaveReached = Math.Max(save.CombatProgress.BestWaveReached, progress.HighestWaveReached);
            save.CurrentStage = progress.CurrentWave;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
