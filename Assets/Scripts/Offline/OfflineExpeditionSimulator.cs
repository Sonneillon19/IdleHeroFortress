using System.Collections.Generic;
using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Characters.Runtime;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Gameplay.Encounters;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression;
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
            float seconds = EstimateFight(party, enemies, context, lineup, limit, out bool defeated);
            result = $"{lineup[0].DisplayName} · Oleada {wave}\n";
            if (defeated)
            {
                result += "Tu formación fue derrotada. Mejora a tus héroes y vuelve a intentar.";
                return false;
            }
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

            if (ForestStory.Advance(save, progress)) return false;
            var party = BuildParty(save, heroes, territory, progress);
            if (party.Count == 0)
                return false;

            if (progress.IsFarming && !progress.RequiresManualRetry)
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

                float bossLimit = Mathf.Max(1f, territory.BossTimeLimitSeconds * context.BossTimerMultiplier);
                float timeLimit = context.IsBoss ? Mathf.Min(availableSeconds, bossLimit) : availableSeconds;
                float fightSeconds = EstimateFight(party, enemies, context, lineup, timeLimit, out bool defeated);
                bool bossEscaped = context.IsBoss && fightSeconds >= bossLimit;
                float encounterSeconds = bossEscaped ? bossLimit : fightSeconds;
                if (encounterSeconds > availableSeconds)
                    break;

                availableSeconds -= encounterSeconds;
                expedition ??= report.GetExpedition(territory, initialWave);
                if (defeated)
                {
                    progress.EnterDefeatFarm(wave);
                    continue;
                }
                if (bossEscaped)
                {
                    progress.EnterBossFarm(wave, territory.GetPreviousFarmableWave(wave));
                    save.Balance.RecordStall(save, progress, heroes.Database,
                        quick ? "Exploración rápida" : "Offline", startingSeconds - availableSeconds);
                    continue;
                }

                CollectRewards(territory, context, lineup, rewards, save, expedition);
                expedition.HighestClearedWave = Mathf.Max(expedition.HighestClearedWave, wave);
                if (progress.IsFarming) expedition.FarmVictories++;
                else expedition.WavesCleared++;
                progress.AdvanceAfterVictory(wave, context.IsBoss, territory.FarmVictoriesBeforeBossRetry);
                if (progress.CurrentWave > wave)
                {
                    var recruit = heroes.Database.RecruitAfterVictory(save, territory.TerritoryId, wave);
                    if (recruit != null)
                    {
                        expedition.RecruitedHeroes.Add(recruit.HeroId);
                        party = BuildParty(save, heroes, territory, progress);
                    }
                }
                if (ForestStory.Advance(save, progress))
                {
                    if (save.ForestChapter == ForestChapter.Training)
                        AddReward(rewards, ResourceType.Gold, ForestStory.TrainingGold);
                    break;
                }
            }

            if (expedition == null)
                return false;

            save.Balance.Current.Seconds += startingSeconds - availableSeconds;
            expedition.CurrentWave = progress.CurrentWave;
            expedition.BlockedBossWave = progress.IsFarming ? progress.BlockedBossWave : 0;
            expedition.PendingRetryWave = progress.PendingRetryWave;
            foreach (var reward in rewards)
                report.AddExpeditionResource(expedition, reward.Key, reward.Value);
            return true;
        }

        private static List<(HeroSkillStats Skill, HeroRuntimeStats Stats, Vector3 Position)> BuildParty(
            SaveData save, HeroSpawner spawner, TerritoryDefinition territory, TerritoryProgressData progressSnapshot)
        {
            var party = new List<(HeroSkillStats, HeroRuntimeStats, Vector3)>();
            foreach (ArmySlot assignment in ArmyData.FromSaveData(save.Army).Slots)
            {
                if (!assignment.HasHero)
                    continue;

                BoardSlot slot = spawner.Board.GetSlotByDeploymentIndex(assignment.SlotIndex);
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

        private struct Fighter
        {
            public Vector3 Position;
            public int Health;
            public int MaxHealth;
            public int Damage;
            public float Range;
            public float Cooldown;
            public float SpawnTime;
            public float NextAttack;
            public HeroSkillStats Skill;
            public float NextSkill;
        }

        // Resolve only attack and skill times. The formation starts each wave at full health.
        private static float EstimateFight(
            List<(HeroSkillStats Skill, HeroRuntimeStats Stats, Vector3 Position)> party,
            EnemySpawner spawner, EncounterContext context, List<EnemyDefinition> lineup,
            float timeLimit, out bool defeated)
        {
            defeated = false;
            var heroes = new Fighter[party.Count];
            for (int i = 0; i < party.Count; i++)
            {
                var hero = party[i];
                float cooldown = Mathf.Max(0.05f, hero.Stats.AttackCooldown);
                heroes[i] = new Fighter
                {
                    Position = hero.Position,
                    Health = hero.Stats.MaxHealth,
                    MaxHealth = hero.Stats.MaxHealth,
                    Damage = ScaleDamage(hero.Stats.AttackDamage, context),
                    Range = hero.Stats.AttackRange,
                    Cooldown = cooldown,
                    NextAttack = cooldown,
                    Skill = hero.Skill,
                    NextSkill = hero.Skill.Type == HeroSkillType.None ? float.PositiveInfinity : hero.Skill.Cooldown
                };
            }

            var enemies = new Fighter[lineup.Count];
            for (int i = 0; i < lineup.Count; i++)
            {
                var enemy = lineup[i];
                var scaling = enemy.Prefab.GetComponent<EnemyScalingComponent>();
                float spawn = i * spawner.SpawnDelay;
                float cooldown = Mathf.Max(0.05f, enemy.AttackCooldown);
                enemies[i] = new Fighter
                {
                    Position = spawner.DeploymentLayout.GetWorldPosition(i, lineup.Count, context.IsBoss),
                    Health = scaling != null ? scaling.GetScaledHealth(enemy, context) : enemy.MaxHealth,
                    Damage = EnemyScalingComponent.GetAttackDamage(enemy, context),
                    Range = EnemyScalingComponent.ExpeditionRange(enemy.AttackRange),
                    SpawnTime = spawn,
                    Cooldown = cooldown,
                    NextAttack = spawn + cooldown,
                    NextSkill = float.PositiveInfinity
                };
            }

            int aliveHeroes = heroes.Length;
            int aliveEnemies = enemies.Length;
            while (true)
            {
                float time = Mathf.Min(NextAction(heroes), NextAction(enemies));
                if (time > timeLimit || (context.IsBoss && time >= timeLimit)) return float.PositiveInfinity;

                for (int i = 0; i < heroes.Length; i++)
                {
                    ref var hero = ref heroes[i];
                    if (hero.Health <= 0 || (hero.NextAttack > time && hero.NextSkill > time)) continue;

                    int damage = 0;
                    if (hero.NextAttack <= time)
                    {
                        damage = hero.Damage;
                        hero.NextAttack += hero.Cooldown;
                    }
                    if (hero.NextSkill <= time)
                    {
                        hero.NextSkill += hero.Skill.Cooldown;
                        if (hero.Skill.Healing > 0)
                            hero.Health += Mathf.Min(hero.Skill.Healing, hero.MaxHealth - hero.Health);
                        else if (hero.Skill.DamageHits > 0)
                            damage += Mathf.Min(int.MaxValue - damage, ScaleDamage(hero.Skill.Power, context));
                    }
                    if (HitNearest(hero, enemies, time, damage) && --aliveEnemies == 0)
                        return Mathf.Max(1f, time);
                }

                for (int i = 0; i < enemies.Length; i++)
                {
                    ref var enemy = ref enemies[i];
                    if (enemy.Health <= 0 || enemy.NextAttack > time) continue;
                    enemy.NextAttack += enemy.Cooldown;
                    if (HitNearest(enemy, heroes, time, enemy.Damage) && --aliveHeroes == 0)
                    {
                        defeated = true;
                        return Mathf.Max(1f, time);
                    }
                }
            }
        }

        private static float NextAction(Fighter[] party)
        {
            float next = float.PositiveInfinity;
            foreach (var fighter in party)
                if (fighter.Health > 0)
                    next = Mathf.Min(next, Mathf.Min(fighter.NextAttack, fighter.NextSkill));
            return next;
        }

        private static bool HitNearest(Fighter attacker, Fighter[] targets, float time, int damage)
        {
            if (damage <= 0) return false;
            int nearest = -1;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i].Health <= 0 || targets[i].SpawnTime > time) continue;
                float distance = CombatDistanceUtility.SqrDistance(attacker.Position, targets[i].Position);
                if (distance > attacker.Range * attacker.Range || distance >= closest) continue;
                closest = distance;
                nearest = i;
            }

            if (nearest < 0) return false;
            targets[nearest].Health -= damage;
            return targets[nearest].Health <= 0;
        }

        private static int ScaleDamage(int damage, EncounterContext context) =>
            damage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(damage * context.HeroDamageMultiplier));

        private void CollectRewards(TerritoryDefinition territory, EncounterContext context,
            List<EnemyDefinition> lineup, Dictionary<ResourceType, long> rewards, SaveData save, OfflineExpeditionSummary expedition)
        {
            var encounter = new EncounterRuntime(context);
            for (int i = 0; i < lineup.Count; i++)
            {
                EnemyDefinition enemy = lineup[i];
                if (enemy.LootTable != null)
                    CollectTable(enemy.LootTable, LootContextBuilder.FromEnemyDefeat(enemy, encounter, i), rewards, save, expedition);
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

        private void CollectTable(LootTable table, LootContext context, Dictionary<ResourceType, long> rewards,
            SaveData victorySave = null, OfflineExpeditionSummary expedition = null)
        {
            if (table == null)
                return;

            foreach (LootResult result in lootResolver.Resolve(table, context, victorySave))
            {
                if (result.IsValid && result.LootType == LootType.Resource)
                    AddReward(rewards, result.Definition.ResourceType, result.Amount);
                else if (result.FirstVictory)
                {
                    var item = EquipmentLootGrantHandler.CreateInstance(result, context, InventoryService.Instance?.RarityRuleSet).ToSaveData();
                    if (victorySave.AddFirstVictoryEquipment(item))
                        expedition.FirstVictoryEquipment.Add(item);
                }
            }
        }

        private static void AddReward(Dictionary<ResourceType, long> rewards, ResourceType type, long amount)
        {
            rewards.TryGetValue(type, out long previous);
            rewards[type] = previous + System.Math.Clamp(amount, 0L, long.MaxValue - previous);
        }
    }
}
