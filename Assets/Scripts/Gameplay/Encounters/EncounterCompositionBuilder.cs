using System;
using System.Collections.Generic;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Progression.Territories;

namespace IdleHeroFortress.Gameplay.Encounters
{
    public static class EncounterCompositionBuilder
    {
        public static List<EnemyDefinition> Build(
            TerritoryDefinition territory,
            EncounterContext context)
        {
            List<EnemyDefinition> result = new();

            if (territory == null || context == null)
                return result;

            Random random = new(context.DeterministicSeed);

            if (context.IsBoss)
            {
                EnemyDefinition boss = SelectValid(
                    territory.Bosses,
                    context.WaveNumber,
                    random,
                    requireBoss: true);

                if (boss != null)
                    result.Add(boss);

                return result;
            }

            int amount = territory.CalculateEnemiesForWave(context.WaveNumber);
            List<EnemyDefinition> pool = context.IsElite && territory.EliteEnemies.Count > 0
                ? territory.EliteEnemies
                : territory.NormalEnemies;

            for (int i = 0; i < amount; i++)
            {
                EnemyDefinition selected = SelectValid(
                    pool,
                    context.WaveNumber,
                    random,
                    requireBoss: false);

                if (selected != null)
                    result.Add(selected);
            }

            return result;
        }

        private static EnemyDefinition SelectValid(
            IReadOnlyList<EnemyDefinition> definitions,
            int waveNumber,
            Random random,
            bool requireBoss)
        {
            if (definitions == null || definitions.Count == 0)
                return null;

            List<EnemyDefinition> valid = new();

            for (int i = 0; i < definitions.Count; i++)
            {
                EnemyDefinition definition = definitions[i];

                if (definition == null || definition.Prefab == null)
                    continue;

                if (definition.MinWave > waveNumber)
                    continue;

                if (requireBoss && !definition.IsBoss)
                    continue;

                if (!requireBoss && definition.IsBoss)
                    continue;

                valid.Add(definition);
            }

            if (valid.Count == 0)
                return null;

            return valid[random.Next(0, valid.Count)];
        }
    }
}
