using System;
using System.Collections.Generic;
using System.Text;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Equipment.Factory;
using IdleHeroFortress.Equipment.Forge.Recipes;
using IdleHeroFortress.Equipment.Forge;
using IdleHeroFortress.Equipment.Runtime;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Gameplay.Expedition;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Loot.Presentation;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Offline;
using IdleHeroFortress.Progression.Prestige;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using IdleHeroFortress.UI.Fortress;
using IdleHeroFortress.UI.Framework;
using UnityEngine;

namespace IdleHeroFortress.DeveloperTools
{
    /// <summary>Development-only facade over real game systems.</summary>
    public sealed class DeveloperToolsService : MonoBehaviour
    {
        internal const float DefaultQuickExpeditionHours = 8f;
        internal const float MaximumQuickExpeditionHours = 168f;

        public static DeveloperToolsService Instance { get; private set; }

        [Header("Availability")]
        [SerializeField] private bool allowInEditor = true;
        [SerializeField] private bool allowInDevelopmentBuild = true;

        [Header("Content Databases")]
        [SerializeField] private HeroDatabase heroDatabase;
        [SerializeField] private EquipmentDatabase equipmentDatabase;

        [Header("Logging")]
        [SerializeField] private bool logSuccessfulOperations = true;

        public bool IsAvailable
        {
            get
            {
#if UNITY_EDITOR
                if (allowInEditor) return true;
#endif
                return allowInDevelopmentBuild && Debug.isDebugBuild;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public IReadOnlyList<HeroDefinition> GetHeroes() => heroDatabase != null ? heroDatabase.Heroes : Array.Empty<HeroDefinition>();
        public IReadOnlyList<EquipmentDefinition> GetEquipmentDefinitions()
        {
            EquipmentDatabase database = equipmentDatabase != null ? equipmentDatabase : EquipmentService.Instance?.Database;
            return database != null ? database.EquipmentDefinitions : Array.Empty<EquipmentDefinition>();
        }
        public IReadOnlyList<TerritoryDefinition> GetTerritories()
        {
            TerritoryDatabase database = TerritoryManager.Instance?.Database;
            return database?.Territories ?? (IReadOnlyList<TerritoryDefinition>)Array.Empty<TerritoryDefinition>();
        }

        public IReadOnlyList<EnemyDefinition> GetEnemies()
        {
            List<EnemyDefinition> result = new();
            HashSet<string> ids = new(StringComparer.Ordinal);
            IReadOnlyList<TerritoryDefinition> territories = GetTerritories();

            for (int i = 0; i < territories.Count; i++)
            {
                TerritoryDefinition territory = territories[i];
                if (territory == null) continue;
                AddUniqueEnemies(territory.NormalEnemies, result, ids);
                AddUniqueEnemies(territory.EliteEnemies, result, ids);
                AddUniqueEnemies(territory.Bosses, result, ids);
            }

            return result;
        }

        public string ValidateEnemy(EnemyDefinition definition)
        {
            if (definition == null) return "Definition is null.";
            List<string> issues = new();
            if (string.IsNullOrWhiteSpace(definition.EnemyId)) issues.Add("EnemyId is empty");
            if (string.IsNullOrWhiteSpace(definition.DisplayName)) issues.Add("DisplayName is empty");
            if (definition.Prefab == null) issues.Add("Prefab is missing");
            if (definition.MaxHealth <= 0) issues.Add("MaxHealth must be greater than zero");
            if (definition.AttackCooldown <= 0f) issues.Add("AttackCooldown must be greater than zero");
            if (definition.MoveSpeed < 0f) issues.Add("MoveSpeed cannot be negative");
            if (definition.MinWave < 1) issues.Add("MinWave must be at least 1");
            return issues.Count == 0 ? "VALID" : string.Join(" | ", issues);
        }

        public bool IsHeroUnlocked(string heroId)
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            return save != null && save.UnlockedHeroes != null && save.UnlockedHeroes.Contains(heroId);
        }

        public int GetHeroLevel(string heroId)
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            HeroProgressData progress = save?.GetOrCreateHeroProgress(heroId);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        public DeveloperToolResult UnlockHero(string heroId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (string.IsNullOrWhiteSpace(heroId)) return DeveloperToolResult.Fail("HeroId is empty.");
            SaveData save = SaveManager.Instance?.CurrentSave;
            if (save == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            if (heroDatabase == null || heroDatabase.GetHeroById(heroId) == null) return DeveloperToolResult.Fail("Hero definition was not found.");
            save.EnsureDefaults();
            if (save.UnlockedHeroes.Contains(heroId)) return DeveloperToolResult.Ok("Hero is already unlocked.");
            save.UnlockedHeroes.Add(heroId);
            save.GetOrCreateHeroProgress(heroId);
            SaveManager.Instance.TrySave(logSuccess: false);
            EventBus.Publish(new HeroLevelChangedEvent(heroId, 1, 1, HeroProgressChangeReason.Developer));
            EventBus.Publish(new HeroStateChangedEvent(heroId, HeroStateChangeReason.Reward));
            return Success($"Unlocked hero '{heroId}'.");
        }

        public DeveloperToolResult AddHeroLevels(string heroId, int levels)
        {
            if (levels <= 0) return DeveloperToolResult.Fail("Levels must be greater than zero.");
            return ChangeHeroLevel(heroId, (int)Math.Min(int.MaxValue, (long)GetHeroLevel(heroId) + levels));
        }

        public DeveloperToolResult SpawnHero(string heroId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            HeroSpawner spawner = FindFirstObjectByType<HeroSpawner>();
            if (spawner == null) return DeveloperToolResult.Fail("HeroSpawner is unavailable in the active scene.");
            if (heroDatabase == null || heroDatabase.GetHeroById(heroId) == null) return DeveloperToolResult.Fail("Hero definition was not found.");
            spawner.SpawnHeroById(heroId);
            return Success($"Requested runtime spawn for hero '{heroId}'.");
        }

        public DeveloperToolResult HealAllHeroes()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null) return DeveloperToolResult.Fail("CombatRegistry is unavailable.");
            int healed = 0;
            for (int i = 0; i < registry.Heroes.Count; i++)
            {
                HealthComponent hero = registry.Heroes[i];
                CombatStats stats = hero != null ? hero.GetStats() : null;
                if (hero == null || stats == null || !hero.IsAlive) continue;
                hero.Heal(stats.MaxHealth);
                healed++;
            }
            return Success($"Healed {healed} active heroes.");
        }

        public DeveloperToolResult KillAllHeroes()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            CombatRegistry registry = CombatRegistry.Instance;
            if (registry == null) return DeveloperToolResult.Fail("CombatRegistry is unavailable.");
            HealthComponent[] heroes = new HealthComponent[registry.Heroes.Count];
            for (int i = 0; i < registry.Heroes.Count; i++) heroes[i] = registry.Heroes[i];
            int killed = 0;
            for (int i = 0; i < heroes.Length; i++)
            {
                HealthComponent hero = heroes[i];
                if (hero == null || !hero.IsAlive) continue;
                hero.TakeDamage(new DamageInfo(int.MaxValue, gameObject, hero.gameObject));
                killed++;
            }
            return Success($"Defeated {killed} active heroes.");
        }

        public DeveloperToolResult SetHeroLevel(string heroId, int level) => ChangeHeroLevel(heroId, level);

        private DeveloperToolResult ChangeHeroLevel(string heroId, int level)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            SaveData save = SaveManager.Instance?.CurrentSave;
            if (save == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            if (!IsHeroUnlocked(heroId)) return DeveloperToolResult.Fail("Unlock the hero first.");
            HeroProgressData progress = save.GetOrCreateHeroProgress(heroId);
            if (progress == null) return DeveloperToolResult.Fail("Hero progress could not be created.");
            int previous = Mathf.Max(1, progress.Level);
            progress.Level = Mathf.Clamp(level, 1, Progression.UpgradeBatch.MaxCharacterLevel);
            SaveManager.Instance.TrySave(logSuccess: false);
            EventBus.Publish(new HeroLevelChangedEvent(heroId, previous, progress.Level, HeroProgressChangeReason.Developer));
            return Success($"Set '{heroId}' to level {progress.Level:N0}.");
        }

        public DeveloperToolResult JumpToWave(int wave)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (wave < 1 || wave == int.MaxValue)
                return DeveloperToolResult.Fail("Introduce una oleada válida a partir de 1.");

            var territory = TerritoryManager.Instance;
            var waves = FindAnyObjectByType<WaveManager>();
            if (territory?.IsReady != true || territory.ActiveProgress == null || waves == null ||
                SaveManager.Instance?.CurrentSave == null || ExpeditionRuntimeManager.Instance == null)
                return DeveloperToolResult.Fail("La expedición todavía no está lista.");
            if (ExpeditionRuntimeManager.Instance.IsTransitioning || TerritoryPrestigeSystem.Instance?.IsProcessing == true)
                return DeveloperToolResult.Fail("Espera a que termine la transición.");
            if (FindAnyObjectByType<EnemySpawner>()?.IsDeveloperSandboxActive == true)
                return DeveloperToolResult.Fail("Reanuda la expedición desde Enemies antes de saltar.");

            if (!waves.SetActiveWaveForDebug(wave))
                return DeveloperToolResult.Fail("Se cambió la oleada, pero falló el guardado.");
            return Success($"{territory.ActiveTerritory.DisplayName} · Oleada {wave:N0} guardada.");
        }

        public DeveloperToolResult SpawnEnemySandbox(string enemyId, EncounterType type, int wave, int quantity)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            EnemyDefinition definition = FindEnemyById(enemyId);
            if (definition == null) return DeveloperToolResult.Fail("Enemy definition was not found in any territory pool.");
            string validation = ValidateEnemy(definition);
            if (validation != "VALID") return DeveloperToolResult.Fail($"Enemy is invalid: {validation}");
            EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
            if (spawner == null) return DeveloperToolResult.Fail("EnemySpawner is unavailable in the active scene.");
            TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
            if (territory == null) return DeveloperToolResult.Fail("No active territory is available.");
            int safeQuantity = Mathf.Clamp(quantity, 1, 50);
            int safeWave = Mathf.Max(1, wave);
            return spawner.StartDeveloperSandbox(definition, territory, type, safeWave, safeQuantity)
                ? Success($"Started enemy sandbox: {definition.DisplayName} x{safeQuantity}, {type}, wave {safeWave}.")
                : DeveloperToolResult.Fail("Enemy sandbox could not start.");
        }

        public DeveloperToolResult ClearEnemySandbox()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
            if (spawner == null) return DeveloperToolResult.Fail("EnemySpawner is unavailable.");
            spawner.ClearDeveloperSandbox();
            return Success("Enemy sandbox cleared.");
        }

        public DeveloperToolResult ResumeExpeditionAfterSandbox()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
            spawner?.ClearDeveloperSandbox();
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("ExpeditionRuntimeManager is unavailable.");
            return runtime.RestartActiveTerritory("Developer enemy sandbox closed.")
                ? Success("Expedition restart started.")
                : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public string GetBalanceSummary()
        {
            SaveData save = SaveManager.Instance?.CurrentSave;
            if (save == null) return "Partida no disponible.";

            RenacerBalance balance = save.Balance;
            BalanceCycle current = balance.Current;
            int cycle = save.TotalPrestigeCount;
            int wave = TerritoryManager.Instance?.ActiveProgress?.CurrentWave ?? 0;
            var text = new StringBuilder();
            text.AppendLine($"<b>Balance · {cycle:N0} Renacer · Oleada {wave:N0}</b>");
            text.AppendLine($"Tiempo registrado {FormatBalanceTime(current.Seconds)} · Oro {save.Gold:N0} / {long.MaxValue:N0}");
            text.AppendLine($"<b>Oro perdido por límite · Total {balance.LifetimeLost:N0}</b>");
            text.AppendLine($"Este ciclo · En vivo {current.LiveLost:N0} · Offline {current.OfflineLost:N0} · Exploración {current.QuickLost:N0}");
            AppendStall(text, "Primer atasco del ciclo", current.Stall);

            BalanceCycle previous = balance.Previous;
            if (previous?.BestWave > 0)
            {
                long lost = previous.LiveLost + previous.OfflineLost + previous.QuickLost;
                text.AppendLine($"\n<b>Último Renacer</b> · Oleada máxima {previous.BestWave:N0} · {FormatBalanceTime(previous.Seconds)} · Perdido {lost:N0}");
                AppendStall(text, "Atasco anterior", previous.Stall);
            }
            if (balance.FirstStall?.BossWave > 0 && balance.FirstStall.Cycle != cycle &&
                !(previous?.BestWave > 0 && previous.Number == balance.FirstStall.Cycle))
                AppendStall(text, "\nPrimer atasco de la partida", balance.FirstStall);
            return text.ToString();
        }

        private static void AppendStall(StringBuilder text, string title, BossStall stall)
        {
            if (stall == null || stall.BossWave == 0)
            {
                text.AppendLine($"{title} · Sin jefe escapado registrado");
                return;
            }

            text.AppendLine($"<b>{title}</b> · {stall.Cycle} Renacer · {stall.Source} · {stall.Territory}");
            text.AppendLine($"Jefe {stall.BossWave:N0} → Farmeo {stall.FarmWave:N0} · {FormatBalanceTime(stall.Seconds)}");
            text.AppendLine($"Oro {stall.Gold:N0} · Mina {stall.GoldPerSecond:N2} oro/s");
            text.AppendLine("Ejército · " + FormatLevels(stall.Heroes));
            text.AppendLine("Mineros · " + FormatLevels(stall.Miners));
        }

        private static string FormatLevels(List<BalanceLevel> levels) =>
            levels == null || levels.Count == 0 ? "—" :
            string.Join(" · ", levels.ConvertAll(unit => $"{unit.Name} {unit.Level:N0}"));

        private static string FormatBalanceTime(double seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(seconds);
            return $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
        }

        public string GetRuntimeSummary()
        {
            TerritoryManager territoryManager = TerritoryManager.Instance;
            EncounterRuntime encounter = EncounterDirector.Instance?.CurrentEncounter;
            CombatRegistry registry = CombatRegistry.Instance;
            EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
            string territory = territoryManager?.ActiveTerritory != null ? territoryManager.ActiveTerritory.DisplayName : "None";
            int wave = territoryManager?.ActiveProgress?.CurrentWave ?? 0;
            string encounterState = encounter != null ? $"{encounter.Context.EncounterType} / {encounter.State}" : "None";
            return $"Active Territory: {territory}\n" +
                   $"Current Wave: {wave:N0}\n" +
                   $"Encounter: {encounterState}\n" +
                   $"Heroes Registered: {registry?.HeroCount ?? 0}\n" +
                   $"Enemies Registered: {registry?.EnemyCount ?? 0}\n" +
                   $"Enemy Sandbox: {(spawner != null && spawner.IsDeveloperSandboxActive ? "ACTIVE" : "OFF")}\n" +
                   $"Sandbox Enemies: {spawner?.DeveloperSandboxEnemyCount ?? 0}\n" +
                   $"Expedition Transition: {(ExpeditionRuntimeManager.Instance != null && ExpeditionRuntimeManager.Instance.IsTransitioning ? "YES" : "NO")}\n" +
                   $"Time Scale: {Time.timeScale:0.##}\n" +
                   $"FPS: {(Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f):0}";
        }

        public DeveloperToolResult GenerateEquipment(string equipmentId, EquipmentRarity rarity, int level, int? affixSeed = null)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            InventoryService inventory = InventoryService.Instance;
            if (inventory == null) return DeveloperToolResult.Fail("InventoryService is unavailable.");
            EquipmentDatabase database = equipmentDatabase != null ? equipmentDatabase : EquipmentService.Instance?.Database;
            EquipmentDefinition definition = database?.GetById(equipmentId);
            if (definition == null) return DeveloperToolResult.Fail("Equipment definition was not found.");
            try
            {
                EquipmentFactory factory = new(inventory.RarityRuleSet);
                EquipmentInstance instance = factory.Create(definition, rarity, Mathf.Max(1, level), affixSeed);
                if (inventory.GrantInstance(instance, "DeveloperTools") == null)
                    return DeveloperToolResult.Fail("Equipment could not be added to inventory.");
                return Success($"Generated {definition.DisplayName} [{rarity}] Lv.{instance.Level}.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return DeveloperToolResult.Fail("Equipment generation failed. Check the Console.");
            }
        }

        public DeveloperToolResult RemoveEquipment(string instanceId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (InventoryService.Instance == null) return DeveloperToolResult.Fail("InventoryService is unavailable.");
            if (InventoryService.Instance.IsEquipped(instanceId)) return DeveloperToolResult.Fail("Unequip the item before deleting it.");
            return InventoryService.Instance.Remove(instanceId, "DeveloperTools")
                ? Success($"Removed equipment '{instanceId}'.")
                : DeveloperToolResult.Fail("Equipment was not found or could not be removed.");
        }


        public IReadOnlyList<LootTable> GetLootTables()
        {
            List<LootTable> result = new();
            HashSet<LootTable> seen = new();
            IReadOnlyList<TerritoryDefinition> territories = GetTerritories();
            for (int i = 0; i < territories.Count; i++)
            {
                TerritoryDefinition territory = territories[i];
                if (territory == null) continue;
                if (territory.EncounterLootTable != null && seen.Add(territory.EncounterLootTable)) result.Add(territory.EncounterLootTable);
                if (territory.BossBonusLootTable != null && seen.Add(territory.BossBonusLootTable)) result.Add(territory.BossBonusLootTable);
            }
            foreach (EnemyDefinition enemy in GetEnemies())
            {
                if (enemy != null && enemy.LootTable != null && seen.Add(enemy.LootTable))
                    result.Add(enemy.LootTable);
            }
            return result;
        }

        public IReadOnlyList<ForgeRecipeDefinition> GetForgeRecipes()
        {
            return ForgeSystem.Instance?.RecipeDatabase?.Recipes ?? (IReadOnlyList<ForgeRecipeDefinition>)Array.Empty<ForgeRecipeDefinition>();
        }

        public IReadOnlyList<EquipmentInstanceData> GetForgeInventory()
        {
            return InventoryService.Instance?.GetAllItems() ?? (IReadOnlyList<EquipmentInstanceData>)Array.Empty<EquipmentInstanceData>();
        }

        public IReadOnlyList<MissionDefinition> GetMissions()
        {
            return MissionSystem.Instance?.Database?.Missions ?? (IReadOnlyList<MissionDefinition>)Array.Empty<MissionDefinition>();
        }

        public DeveloperToolResult PreviewQuickExpedition(float hours)
        {
            if (!TryBegin(out DeveloperToolResult failure))
                return failure;
            if (float.IsNaN(hours) || hours <= 0f || hours > MaximumQuickExpeditionHours)
                return DeveloperToolResult.Fail($"Introduce una duración mayor que 0 y de hasta {MaximumQuickExpeditionHours:0} horas.");

            return QuickExpedition.TryPreview(hours, out var preview, out string error)
                ? DeveloperToolResult.Ok(QuickExpedition.Describe(preview) + "\nVista previa. La partida permanece intacta.")
                : DeveloperToolResult.Fail(error);
        }

        public DeveloperToolResult RunLootTable(LootTable table, int simulations, int? seed, bool grant)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (table == null) return DeveloperToolResult.Fail("LootTable is missing.");
            LootService service = LootService.Instance;
            if (service == null) return DeveloperToolResult.Fail("LootService is unavailable.");
            int count = Mathf.Clamp(simulations, 1, 1000);
            int totalResults = 0;
            int totalGranted = 0;
            for (int i = 0; i < count; i++)
            {
                int? resolvedSeed = seed.HasValue ? seed.Value + i : null;
                TerritoryDefinition territory = TerritoryManager.Instance?.ActiveTerritory;
                int wave = TerritoryManager.Instance?.ActiveProgress?.CurrentWave ?? 1;
                LootContext context = new("DeveloperTools", territory?.TerritoryId, wave, territory != null && territory.IsBossWave(wave), 1f, resolvedSeed);
                if (grant)
                {
                    LootGrantBatchReport report = service.ResolveAndGrant(table, context);
                    totalResults += report?.ResultCount ?? 0;
                    totalGranted += report?.TotalGrantedAmount ?? 0;
                }
                else
                {
                    IReadOnlyList<LootResult> results = service.Resolve(table, context);
                    totalResults += results?.Count ?? 0;
                }
            }
            return Success(grant
                ? $"Loot grant complete: {count:N0} simulation(s), {totalResults:N0} result(s), {totalGranted:N0} total amount granted."
                : $"Loot resolve complete: {count:N0} simulation(s), {totalResults:N0} result(s). No inventory/resources changed.");
        }

        public DeveloperToolResult PresentDebugLoot(LootType type)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            LootPresentationService service = LootPresentationService.Instance;
            if (service == null) return DeveloperToolResult.Fail("LootPresentationService is unavailable.");
            service.DebugPresentLoot(type, $"Debug {type}", 3);
            return Success($"Queued debug presentation for {type}.");
        }

        public DeveloperToolResult PresentDebugEquipment(EquipmentRarity rarity)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            LootPresentationService service = LootPresentationService.Instance;
            if (service == null) return DeveloperToolResult.Fail("LootPresentationService is unavailable.");
            service.DebugPresentEquipment(rarity);
            return Success($"Queued debug presentation for {rarity} equipment.");
        }

        public DeveloperToolResult SkipAllLootPresentation()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            LootPresentationService service = LootPresentationService.Instance;
            if (service == null) return DeveloperToolResult.Fail("LootPresentationService is unavailable.");
            service.SkipAll();
            return Success("Skipped current and queued loot presentation.");
        }

        public DeveloperToolResult ForgeUpgrade(string instanceId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Upgrade(instanceId)
                : ForgeOperationResult.Failed(ForgeOperationType.Upgrade, ForgeFailureReason.ServiceUnavailable, instanceId, "ForgeSystem is unavailable.");
            return result.Success ? Success(result.Message) : DeveloperToolResult.Fail(result.Message);
        }

        public DeveloperToolResult ForgeSalvage(string instanceId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Salvage(instanceId)
                : ForgeOperationResult.Failed(ForgeOperationType.Salvage, ForgeFailureReason.ServiceUnavailable, instanceId, "ForgeSystem is unavailable.");
            return result.Success ? Success(result.Message) : DeveloperToolResult.Fail(result.Message);
        }

        public DeveloperToolResult ForgeRefine(string instanceId, int affixIndex)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Refine(instanceId, Mathf.Max(0, affixIndex))
                : ForgeOperationResult.Failed(ForgeOperationType.Refinement, ForgeFailureReason.ServiceUnavailable, instanceId, "ForgeSystem is unavailable.");
            return result.Success ? Success(result.Message) : DeveloperToolResult.Fail(result.Message);
        }

        public DeveloperToolResult ForgeCraft(string recipeId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ForgeOperationResult result = ForgeSystem.Instance != null
                ? ForgeSystem.Instance.Craft(recipeId)
                : ForgeOperationResult.Failed(ForgeOperationType.Craft, ForgeFailureReason.ServiceUnavailable, string.Empty, "ForgeSystem is unavailable.");
            return result.Success ? Success(result.Message) : DeveloperToolResult.Fail(result.Message);
        }

        public DeveloperToolResult CompleteMission(string missionId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            MissionSystem system = MissionSystem.Instance;
            MissionDefinition mission = system?.Database?.GetById(missionId);
            if (mission == null) return DeveloperToolResult.Fail("Mission definition was not found.");
            return system.DebugSetMissionProgress(missionId, mission.RequiredAmount)
                ? Success($"Completed mission '{mission.DisplayName}'.")
                : DeveloperToolResult.Fail("Mission could not be completed.");
        }

        public DeveloperToolResult ClaimMission(string missionId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            MissionSystem system = MissionSystem.Instance;
            return system != null && system.ClaimMission(missionId)
                ? Success($"Claimed mission '{missionId}'.")
                : DeveloperToolResult.Fail("Mission is not claimable or could not be claimed.");
        }

        public DeveloperToolResult ResetMission(string missionId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            MissionSystem system = MissionSystem.Instance;
            return system != null && system.DebugResetMission(missionId)
                ? Success($"Reset mission '{missionId}'.")
                : DeveloperToolResult.Fail("Mission could not be reset.");
        }

        public DeveloperToolResult AddResource(ResourceType resourceType, long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (amount <= 0) return DeveloperToolResult.Fail("Amount must be greater than zero.");
            if (ResourceSystem.Instance == null) return DeveloperToolResult.Fail("ResourceSystem is unavailable.");
            ResourceSystem.Instance.Add(resourceType, amount); SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Added {amount:N0} {resourceType}.");
        }

        public DeveloperToolResult SetResource(ResourceType resourceType, long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (ResourceSystem.Instance == null) return DeveloperToolResult.Fail("ResourceSystem is unavailable.");
            long safeAmount = SaveData.ClampResourceAmount(resourceType, amount); ResourceSystem.Instance.SetAmount(resourceType, safeAmount); SaveManager.Instance?.TrySave(logSuccess: false);
            return Success($"Set {resourceType} to {safeAmount:N0}.");
        }

        public DeveloperToolResult UnlockTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            TerritoryManager manager = TerritoryManager.Instance;
            if (manager == null || !manager.IsReady) return DeveloperToolResult.Fail("TerritoryManager is not ready.");
            if (manager.GetTerritory(territoryId) == null) return DeveloperToolResult.Fail("Territory definition was not found.");
            if (manager.IsUnlocked(territoryId)) return DeveloperToolResult.Ok("Territory is already unlocked.");
            return manager.TryUnlockTerritory(territoryId) ? Success($"Unlocked territory '{territoryId}'.") : DeveloperToolResult.Fail("The territory could not be unlocked.");
        }

        public DeveloperToolResult SetActiveTerritory(string territoryId)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("ExpeditionRuntimeManager is unavailable.");
            return runtime.TravelToTerritory(territoryId) ? Success($"Territory travel started for '{territoryId}'.") : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult AddActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (amount <= 0L) return DeveloperToolResult.Fail("Amount must be greater than zero.");
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null) return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");
            return system.AddActiveCurrencyForDebug(amount) ? Success($"Added {amount:N0} active-territory Prestige currency.") : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SetActivePrestigeCurrency(long amount)
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            TerritoryPrestigeSystem system = TerritoryPrestigeSystem.Instance;
            if (system == null) return DeveloperToolResult.Fail("TerritoryPrestigeSystem is unavailable.");
            long safeAmount = Math.Max(0L, amount);
            return system.SetActiveCurrencyForDebug(safeAmount) ? Success($"Set active-territory Prestige currency to {safeAmount:N0}.") : DeveloperToolResult.Fail("Prestige currency could not be changed.");
        }

        public DeveloperToolResult SaveNow()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            return SaveManager.Instance != null && SaveManager.Instance.TrySave() ? Success("Save completed.") : DeveloperToolResult.Fail("Save failed. Check the Console.");
        }

        public DeveloperToolResult ReloadFromDisk()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (SaveManager.Instance == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            SaveManager.Instance.Load(); ResourceSystem.Instance?.EnsureResourceSaveData();
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("Save loaded, but ExpeditionRuntimeManager is unavailable.");
            return runtime.RebuildAfterSaveReload() ? Success("Save reloaded. Runtime rebuild started.") : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult CreateFreshSave()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            if (SaveManager.Instance == null) return DeveloperToolResult.Fail("SaveManager is unavailable.");
            SaveManager.Instance.DeleteSave(); ResourceSystem.Instance?.EnsureResourceSaveData();
            ExpeditionRuntimeManager runtime = ExpeditionRuntimeManager.Instance;
            if (runtime == null) return DeveloperToolResult.Fail("Fresh save created, but ExpeditionRuntimeManager is unavailable.");
            return runtime.RebuildAfterFreshSave()
                ? Success("Fresh save created. Waves are restarting and the first-run tutorial is pending.")
                : DeveloperToolResult.Fail(runtime.LastFailureReason);
        }

        public DeveloperToolResult ReplayFirstRunTutorial()
        {
            if (!TryBegin(out DeveloperToolResult failure)) return failure;
            SaveData save = SaveManager.Instance?.CurrentSave;
            ScreenManager screens = ScreenManager.Instance;
            if (save == null || screens == null ||
                !screens.IsScreenRegistered(FortressHubScreen.DefaultScreenId) ||
                !screens.IsScreenRegistered(FortressHubScreen.BarracksScreenId))
                return DeveloperToolResult.Fail("Abre Combat_Test con una partida activa para probar la guía.");

            save.FirstRunTutorialPending = true;
            save.FirstRunTutorialStep = 0;
            save.ForestGuide = Progression.ForestGuide.Mine;
            save.FirstDefeatHintShown = false;
            screens.OpenScreen(FortressHubScreen.DefaultScreenId, false);
            return Success("Guía de primera partida activada. La formación, las oleadas y los recursos se conservan.");
        }

        private EnemyDefinition FindEnemyById(string enemyId)
        {
            IReadOnlyList<EnemyDefinition> enemies = GetEnemies();
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyDefinition definition = enemies[i];
                if (definition != null && string.Equals(definition.EnemyId, enemyId, StringComparison.Ordinal))
                    return definition;
            }
            return null;
        }

        private static void AddUniqueEnemies(
            IReadOnlyList<EnemyDefinition> source,
            List<EnemyDefinition> destination,
            HashSet<string> ids)
        {
            if (source == null) return;
            for (int i = 0; i < source.Count; i++)
            {
                EnemyDefinition definition = source[i];
                if (definition == null) continue;
                string key = string.IsNullOrWhiteSpace(definition.EnemyId)
                    ? $"instance:{definition.GetInstanceID()}"
                    : definition.EnemyId;
                if (ids.Add(key)) destination.Add(definition);
            }
        }

        private bool TryBegin(out DeveloperToolResult failure)
        {
            if (!IsAvailable) { failure = DeveloperToolResult.Fail("Developer Tools are disabled in this build."); return false; }
            failure = default; return true;
        }

        private DeveloperToolResult Success(string message)
        {
            if (logSuccessfulOperations) Debug.Log($"[DeveloperTools] {message}", this);
            return DeveloperToolResult.Ok(message);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
