using System.Collections.Generic;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Offline
{
    internal sealed class OfflineExpeditionSimulator
    {
        private readonly LootResolver lootResolver = new();

        internal static bool CanExplore(TerritoryDefinition territory, TerritoryProgressData progress) =>
            territory != null && progress != null && progress.IsUnlocked &&
            !string.IsNullOrWhiteSpace(territory.TerritoryId) && territory.TerritoryId == progress.TerritoryId;

        internal static bool TryDungeon(SaveData save, TerritoryDefinition territory, TerritoryProgressData progress,
            HeroSpawner heroes, EnemySpawner enemies, out string result)
        {
            result = "Necesitas un ejército preparado en Forgotten Forest.";
            if (save == null || territory?.TerritoryId != "forgotten_forest" || progress == null ||
                heroes?.Database == null || heroes.Board == null || !heroes.Board.IsReady ||
                enemies == null || !enemies.SupportsOfflineSimulation || enemies.IsDeveloperSandboxActive)
                return false;

            int interval = Mathf.Max(2, territory.BossInterval);
            int wave = progress.HighestWaveReached / interval * interval;
            if (wave == 0)
            {
                result = $"Alcanza la oleada {interval} para entrar.";
                return false;
            }
            var party = BuildParty(save, heroes, territory, progress);
            if (party.Count == 0) return false;
            var context = EncounterDirector.CreateContextForProgress(territory, wave, progress, true);
            var lineup = EncounterCompositionBuilder.Build(territory, context);
            if (lineup.Count == 0) return false;
            float limit = Mathf.Max(1f, territory.BossTimeLimitSeconds * context.BossTimerMultiplier);
            float seconds = EstimateFight(party, enemies, context, lineup);
            result = $"{lineup[0].DisplayName} · Oleada {wave}\n";
            if (seconds >= limit)
            {
                result += $"Tiempo agotado ({limit:0.#} s). Mejora tu equipo y vuelve a intentar.";
                return false;
            }
            result += $"Victoria en {seconds:0.#} s";
            return true;
        }

        internal bool Simulate(SaveData save, TerritoryDefinition territory, TerritoryProgressData progress,
            HeroSpawner heroes, EnemySpawner enemies, float availableSeconds, OfflineProgressData report, bool quick = false)
        {
            if (!CanExplore(territory, progress) || save == null || report == null ||
                heroes == null || heroes.Database == null || heroes.Board == null ||
                enemies == null || !enemies.SupportsOfflineSimulation)
                return false;

            var party = BuildParty(save, heroes, territory, progress);
            if (party.Count == 0)
                return false;

            if (progress.IsFarming)
            {
                if (!territory.IsBossWave(progress.BlockedBossWave))
                    progress.CancelBossFarm(progress.CurrentWave);
                else
                {
                    progress.FarmWave = territory.GetPreviousFarmableWave(progress.BlockedBossWave);
                    if (progress.CurrentWave != progress.BlockedBossWave)
                        progress.CurrentWave = progress.FarmWave;
                }
            }

            var rewards = new Dictionary<ResourceType, long>();
            float startingSeconds = availableSeconds;
            int initialWave = progress.CurrentWave;
            OfflineExpeditionSummary expedition = null;
            while (availableSeconds >= 1f && progress.CurrentWave < int.MaxValue)
            {
                int wave = progress.CurrentWave;
                var context = EncounterDirector.CreateContextForProgress(territory, wave, progress, true);
                List<EnemyDefinition> lineup = EncounterCompositionBuilder.Build(territory, context);
                if (lineup.Count == 0)
                    break;

                float winSeconds = EstimateFight(party, enemies, context, lineup);
                float bossLimit = Mathf.Max(1f, territory.BossTimeLimitSeconds * context.BossTimerMultiplier);
                bool bossEscaped = context.IsBoss && winSeconds >= bossLimit;
                float encounterSeconds = bossEscaped ? bossLimit : winSeconds;
                if (encounterSeconds > availableSeconds)
                    break;

                availableSeconds -= encounterSeconds;
                expedition ??= report.GetExpedition(territory, initialWave);
                if (bossEscaped)
                {
                    progress.EnterBossFarm(wave, territory.GetPreviousFarmableWave(wave));
                    save.Balance.RecordStall(save, progress, heroes.Database,
                        quick ? "Exploración rápida" : "Offline", startingSeconds - availableSeconds);
                    continue;
                }

                CollectRewards(territory, context, lineup, rewards);
                expedition.HighestClearedWave = Mathf.Max(expedition.HighestClearedWave, wave);
                if (progress.IsFarming && !context.IsBoss)
                {
                    expedition.FarmVictories++;
                    progress.RegisterFarmVictory();
                    if (progress.FarmVictoriesSinceBossFailure >= Mathf.Max(1, territory.FarmVictoriesBeforeBossRetry))
                        progress.BeginBossRetry();
                }
                else
                {
                    expedition.WavesCleared++;
                    if (context.IsBoss && progress.IsFarming)
                        progress.ClearBossBlock(wave);
                    progress.RegisterWaveReached(wave + 1);
                }
            }

            if (expedition == null)
                return false;

            save.Balance.Current.Seconds += startingSeconds - availableSeconds;
            expedition.CurrentWave = progress.CurrentWave;
            expedition.BlockedBossWave = progress.IsFarming ? progress.BlockedBossWave : 0;
            foreach (var reward in rewards)
                report.AddExpeditionResource(expedition, reward.Key, reward.Value);
            return true;
        }

        private static List<(HeroSkillStats Skill, HeroRuntimeStats Stats, Vector3 Position)> BuildParty(
            SaveData save, HeroSpawner spawner, TerritoryDefinition territory, TerritoryProgressData progressSnapshot)
        {
            var party = new List<(HeroSkillStats, HeroRuntimeStats, Vector3)>();
            int index = 0;
            foreach (ArmySlot assignment in ArmyData.FromSaveData(save.Army).Slots)
            {
                if (!assignment.HasHero)
                    continue;

                BoardSlot slot = spawner.Board.GetSlotByDeploymentIndex(index++);
                if (slot == null)
                    break;

                HeroDefinition hero = spawner.Database.GetHeroById(assignment.HeroId);
                if (hero == null || hero.HeroPrefab == null)
                    continue;

                HeroProgressData progress = save.GetHeroProgress(hero.HeroId);
                int level = progress?.Level ?? 1;
                var skill = HeroSkillStats.Calculate(hero, level, progress?.SkillRank ?? 1,
                    TerritoryPrestigeProgressData.HeroMultiplier(progressSnapshot?.Prestige?.PrestigeCount ?? 0),
                    HeroRarityTable.Get(hero.GetRarity(save)));
                party.Add((skill, HeroRuntimeStatsCalculator.CalculateSnapshot(hero, level, save, territory, progressSnapshot),
                    slot.transform.position));
            }
            return party;
        }

        // The current expedition has stationary enemies with offense disabled. Estimate
        // time to defeat each target from the reachable party's sustained attack rate.
        private static float EstimateFight(
            List<(HeroSkillStats Skill, HeroRuntimeStats Stats, Vector3 Position)> party,
            EnemySpawner spawner, EncounterContext context, List<EnemyDefinition> lineup)
        {
            float seconds = 0f;
            for (int i = 0; i < lineup.Count; i++)
            {
                Vector3 target = spawner.DeploymentLayout.GetWorldPosition(i, lineup.Count, context.IsBoss);
                float damagePerSecond = 0f;
                float firstAttack = float.PositiveInfinity;
                foreach (var hero in party)
                {
                    if (!CombatDistanceUtility.IsWithinRange(hero.Position, target, hero.Stats.AttackRange))
                        continue;

                    float cooldown = Mathf.Max(0.05f, hero.Stats.AttackCooldown);
                    int damage = ScaleDamage(hero.Stats.AttackDamage, context);
                    if (damage > 0)
                    {
                        firstAttack = Mathf.Min(firstAttack, cooldown);
                        damagePerSecond += damage / cooldown;
                    }

                    // The party takes no damage in this simulation, so healing
                    // has no effect on time to defeat the target.
                    int skillDamage = ScaleDamage(hero.Skill.Power, context);
                    if (hero.Skill.DamageHits > 0 && skillDamage > 0)
                    {
                        float skillCooldown = hero.Skill.Cooldown;
                        firstAttack = Mathf.Min(firstAttack, skillCooldown);
                        damagePerSecond += skillDamage / skillCooldown;
                    }
                }

                if (damagePerSecond <= 0f)
                    return float.PositiveInfinity;

                EnemyDefinition enemy = lineup[i];
                EnemyScalingComponent scaling = enemy.Prefab.GetComponent<EnemyScalingComponent>();
                int hp = scaling != null ? scaling.GetScaledHealth(enemy, context) : enemy.MaxHealth;
                seconds = Mathf.Max(seconds, i * spawner.SpawnDelay) + Mathf.Max(firstAttack, hp / damagePerSecond);
            }

            return Mathf.Max(1f, seconds + 0.5f);
        }

        private static int ScaleDamage(int damage, EncounterContext context) =>
            damage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(damage * context.HeroDamageMultiplier));

        private void CollectRewards(TerritoryDefinition territory, EncounterContext context,
            List<EnemyDefinition> lineup, Dictionary<ResourceType, long> rewards)
        {
            var encounter = new EncounterRuntime(context);
            for (int i = 0; i < lineup.Count; i++)
            {
                EnemyDefinition enemy = lineup[i];
                if (enemy.LootTable != null)
                    CollectTable(enemy.LootTable, LootContextBuilder.FromEnemyDefeat(enemy, encounter, i), rewards);
                if (enemy.GrantsScaledGold)
                {
                    var scaling = enemy.Prefab.GetComponent<EnemyScalingComponent>();
                    AddReward(rewards, ResourceType.Gold, scaling != null ? scaling.GetScaledGold(enemy, context) : enemy.GoldReward);
                }
            }

            if (territory.EncounterLootTable == null && (!context.IsBoss || territory.BossBonusLootTable == null))
            {
                var fallback = TerritoryEncounterRewardResolver.BuildLegacyRewardBundle(territory, encounter);
                if (fallback != null)
                    foreach (var reward in fallback.Rewards)
                        AddReward(rewards, reward.ResourceType, reward.Amount);
                return;
            }

            CollectTable(territory.EncounterLootTable, LootContextBuilder.FromEncounterCompletion(encounter, "TerritoryCompletion"), rewards);
            if (context.IsBoss)
                CollectTable(territory.BossBonusLootTable, LootContextBuilder.FromEncounterCompletion(encounter, "BossBonus"), rewards);
        }

        private void CollectTable(LootTable table, LootContext context, Dictionary<ResourceType, long> rewards)
        {
            if (table == null)
                return;

            foreach (LootResult result in lootResolver.Resolve(table, context))
            {
                if (result.IsValid && result.LootType == LootType.Resource)
                    AddReward(rewards, result.Definition.ResourceType, result.Amount);
            }
        }

        private static void AddReward(Dictionary<ResourceType, long> rewards, ResourceType type, int amount)
        {
            rewards.TryGetValue(type, out long previous);
            rewards[type] = previous + Mathf.Max(0, amount);
        }
    }
}
