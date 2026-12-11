#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Territories;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class EnemyStudioModule : IContentStudioModule
    {
        private enum TerritoryPool { Normal, Elite, Boss }

        private string enemyName = "New Enemy";
        private string enemyId = "enemy_new_enemy";
        private int maxHealth = 50;
        private int attackDamage = 5;
        private float attackRange = 1.5f;
        private float attackCooldown = 1.5f;
        private float moveSpeed = 1.5f;
        private int minWave = 1;
        private bool isBoss;
        private int goldReward = 1;
        private LootTable lootTable;
        private bool keepScaledGoldWithLoot;
        private GameObject prefabTemplateOverride;
        private Sprite portrait;
        private Sprite combatSprite;
        private bool autoRegisterInTerritory;
        private TerritoryDefinition targetTerritory;
        private TerritoryPool territoryPool;
        private string search = string.Empty;
        private Vector2 browseScroll;

        public string Id => "enemies";
        public string DisplayName => "Enemies";
        public int SortOrder => 150;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context) => prefabTemplateOverride ??= context.Settings.EnemyPrefabTemplate;

        public void DrawGUI(ContentStudioContext context)
        {
            DrawCreate(context);
            GUILayout.Space(16f);
            DrawBrowse(context);
        }

        private void DrawCreate(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Enemy", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Creates definition + prefab and can register directly in a territory pool. Use a configured template so the runtime components are inherited.", UnityEditor.MessageType.Info);
            enemyName = EditorGUILayout.TextField("Enemy Name", enemyName);
            enemyId = EditorGUILayout.TextField("Enemy Id", enemyId);
            maxHealth = Mathf.Max(1, EditorGUILayout.IntField("Max Health", maxHealth));
            attackDamage = Mathf.Max(0, EditorGUILayout.IntField("Attack Damage", attackDamage));
            attackRange = Mathf.Max(0f, EditorGUILayout.FloatField("Attack Range", attackRange));
            attackCooldown = Mathf.Max(0.05f, EditorGUILayout.FloatField("Attack Cooldown", attackCooldown));
            moveSpeed = Mathf.Max(0f, EditorGUILayout.FloatField("Move Speed", moveSpeed));
            minWave = Mathf.Max(1, EditorGUILayout.IntField("Min Wave", minWave));
            isBoss = EditorGUILayout.Toggle("Boss", isBoss);
            goldReward = Mathf.Max(0, EditorGUILayout.IntField("Base Gold Reward", goldReward));
            lootTable = (LootTable)EditorGUILayout.ObjectField("Loot Table", lootTable, typeof(LootTable), false);
            if (lootTable != null)
                keepScaledGoldWithLoot = EditorGUILayout.Toggle("Also Grant Scaled Gold", keepScaledGoldWithLoot);
            prefabTemplateOverride = (GameObject)EditorGUILayout.ObjectField("Prefab Template", prefabTemplateOverride, typeof(GameObject), false);
            portrait = ContentStudioAssetUtility.DrawSpriteField("Portrait", portrait);
            combatSprite = ContentStudioAssetUtility.DrawSpriteField("Combat Sprite", combatSprite);
            autoRegisterInTerritory = EditorGUILayout.Toggle("Register In Territory", autoRegisterInTerritory);
            if (autoRegisterInTerritory)
            {
                targetTerritory = (TerritoryDefinition)EditorGUILayout.ObjectField("Target Territory", targetTerritory, typeof(TerritoryDefinition), false);
                territoryPool = isBoss ? TerritoryPool.Boss : (TerritoryPool)EditorGUILayout.EnumPopup("Territory Pool", territoryPool);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Generate Id", GUILayout.Width(110f))) enemyId = ContentStudioAssetUtility.ToStableId("enemy", enemyName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(enemyName) || string.IsNullOrWhiteSpace(enemyId)))
            {
                if (GUILayout.Button("Create Enemy", GUILayout.Height(30f))) CreateEnemy(context);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawBrowse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Enemies", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Elite/Boss create independent variants with copied prefabs and tuned starter stats. Delete removes the enemy from every territory pool before deleting the definition.", UnityEditor.MessageType.None);
            search = EditorGUILayout.TextField("Search", search);
            browseScroll = EditorGUILayout.BeginScrollView(browseScroll, GUILayout.MinHeight(230f), GUILayout.MaxHeight(410f));

            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                EnemyDefinition enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy == null) continue;
                string haystack = $"{enemy.DisplayName} {enemy.EnemyId} {(enemy.IsBoss ? "boss" : "normal")}";
                if (!string.IsNullOrWhiteSpace(search) && haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{enemy.DisplayName}  [{enemy.EnemyId}] {(enemy.IsBoss ? "BOSS" : string.Empty)}", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Ping", GUILayout.Width(40f))) EditorGUIUtility.PingObject(enemy);
                if (GUILayout.Button("Open", GUILayout.Width(42f))) Selection.activeObject = enemy;
                if (enemy.Prefab != null && GUILayout.Button("Prefab", GUILayout.Width(48f))) AssetDatabase.OpenAsset(enemy.Prefab);
                if (GUILayout.Button("Copy", GUILayout.Width(42f))) DuplicateVariant(context, enemy, " Copy", "copy", 1f, 1f, false);
                if (!enemy.IsBoss && GUILayout.Button("Elite", GUILayout.Width(42f))) DuplicateVariant(context, enemy, " Elite", "elite", 2f, 1.5f, false);
                if (!enemy.IsBoss && GUILayout.Button("Boss", GUILayout.Width(42f))) DuplicateVariant(context, enemy, " Boss", "boss", 10f, 2f, true);
                if (GUILayout.Button("Delete", GUILayout.Width(46f))) DeleteEnemy(context, enemy);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void CreateEnemy(ContentStudioContext context)
        {
            string normalizedId = enemyId.Trim();
            if (FindEnemyById(normalizedId) != null)
            {
                context.Notify($"Enemy Id '{normalizedId}' already exists.", MessageType.Error);
                return;
            }

            try
            {
                string safeName = ContentStudioAssetUtility.SanitizeFileName(enemyName, "NewEnemy");
                string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.EnemiesRoot, safeName, context.Settings.CreateSupportFolders);
                string definitionPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");
                string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Prefabs/{safeName}.prefab");
                GameObject prefab = ContentStudioAssetUtility.CreateOrCopyPrefab(prefabTemplateOverride != null ? prefabTemplateOverride : context.Settings.EnemyPrefabTemplate, prefabPath, safeName);

                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.EnemyId = normalizedId;
                definition.DisplayName = enemyName.Trim();
                definition.Prefab = prefab;
                definition.Portrait = portrait;
                definition.CombatSprite = combatSprite;
                definition.MaxHealth = maxHealth;
                definition.AttackDamage = attackDamage;
                definition.AttackRange = attackRange;
                definition.AttackCooldown = attackCooldown;
                definition.MoveSpeed = moveSpeed;
                definition.MinWave = minWave;
                definition.IsBoss = isBoss;
                definition.GoldReward = goldReward;
                definition.LootTable = lootTable;
                definition.KeepScaledGoldWithLoot = lootTable != null && keepScaledGoldWithLoot;
                AssetDatabase.CreateAsset(definition, definitionPath);

                if (autoRegisterInTerritory && targetTerritory != null)
                    RegisterInTerritory(targetTerritory, definition, isBoss ? TerritoryPool.Boss : territoryPool);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ContentStudioAssetUtility.PingAndSelect(definition, context.Settings);
                context.Notify($"Enemy '{definition.DisplayName}' created successfully.", MessageType.Success);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                context.Notify($"Could not create enemy: {ex.Message}", MessageType.Error);
            }
        }

        private static void DuplicateVariant(ContentStudioContext context, EnemyDefinition source, string displaySuffix, string idSuffix, float healthMultiplier, float damageMultiplier, bool boss)
        {
            string newName = source.DisplayName + displaySuffix;
            string baseId = string.IsNullOrWhiteSpace(source.EnemyId) ? ContentStudioAssetUtility.ToStableId("enemy", source.DisplayName) : source.EnemyId;
            string newId = baseId + "_" + idSuffix;
            int suffix = 2;
            while (FindEnemyById(newId) != null) newId = baseId + "_" + idSuffix + "_" + suffix++;

            try
            {
                string safeName = ContentStudioAssetUtility.SanitizeFileName(newName, source.name + "_Copy");
                string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.EnemiesRoot, safeName, context.Settings.CreateSupportFolders);
                string definitionPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");
                string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Prefabs/{safeName}.prefab");
                GameObject prefab = ContentStudioAssetUtility.CreateOrCopyPrefab(source.Prefab, prefabPath, safeName);

                EnemyDefinition copy = UnityEngine.Object.Instantiate(source);
                copy.name = safeName + "Definition";
                copy.EnemyId = newId;
                copy.DisplayName = newName;
                copy.Prefab = prefab;
                copy.MaxHealth = Mathf.Max(1, Mathf.RoundToInt(source.MaxHealth * healthMultiplier));
                copy.AttackDamage = Mathf.Max(0, Mathf.RoundToInt(source.AttackDamage * damageMultiplier));
                copy.IsBoss = boss;
                AssetDatabase.CreateAsset(copy, definitionPath);
                AssetDatabase.SaveAssets();
                ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
                context.Notify($"Enemy variant '{copy.DisplayName}' created. Register it in the desired territory pool when ready.", MessageType.Success);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                context.Notify($"Could not create enemy variant: {ex.Message}", MessageType.Error);
            }
        }

        private static void DeleteEnemy(ContentStudioContext context, EnemyDefinition enemy)
        {
            if (context.Settings.ConfirmDestructiveActions && !EditorUtility.DisplayDialog("Delete Enemy Definition", $"Delete '{enemy.DisplayName}' definition? It will first be removed from all territory pools. The prefab/support folder are preserved.", "Delete Definition", "Cancel"))
                return;

            RemoveFromAllTerritories(enemy);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(enemy));
            AssetDatabase.SaveAssets();
            context.Notify("Enemy definition deleted and removed from territory pools.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static EnemyDefinition FindEnemyById(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                EnemyDefinition enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy != null && string.Equals(enemy.EnemyId, id, StringComparison.OrdinalIgnoreCase)) return enemy;
            }
            return null;
        }

        private static void RegisterInTerritory(TerritoryDefinition territory, EnemyDefinition definition, TerritoryPool pool)
        {
            List<EnemyDefinition> list = pool switch { TerritoryPool.Elite => territory.EliteEnemies, TerritoryPool.Boss => territory.Bosses, _ => territory.NormalEnemies };
            if (list.Contains(definition)) return;
            Undo.RecordObject(territory, "Register Enemy In Territory");
            list.Add(definition);
            EditorUtility.SetDirty(territory);
        }

        private static void RemoveFromAllTerritories(EnemyDefinition enemy)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (territory == null) continue;
                bool changed = territory.NormalEnemies.Remove(enemy) | territory.EliteEnemies.Remove(enemy) | territory.Bosses.Remove(enemy);
                if (changed) EditorUtility.SetDirty(territory);
            }
        }

        private static bool IsRegisteredAnywhere(EnemyDefinition enemy)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (territory != null && (territory.NormalEnemies.Contains(enemy) || territory.EliteEnemies.Contains(enemy) || territory.Bosses.Contains(enemy))) return true;
            }
            return false;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, EnemyDefinition> ids = new(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                EnemyDefinition enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy == null) continue;

                if (string.IsNullOrWhiteSpace(enemy.EnemyId))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{enemy.name}' has no EnemyId.", enemy);
                else if (ids.TryGetValue(enemy.EnemyId, out EnemyDefinition duplicate))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"Duplicate EnemyId '{enemy.EnemyId}' in '{duplicate.name}' and '{enemy.name}'.", enemy);
                else ids.Add(enemy.EnemyId, enemy);

                if (string.IsNullOrWhiteSpace(enemy.DisplayName))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{enemy.name}' has no DisplayName.", enemy);
                if (enemy.CombatSprite == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{enemy.DisplayName}' has no combat sprite yet.", enemy);

                if (enemy.Prefab == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{enemy.DisplayName}' has no prefab.", enemy);
                else
                {
                    if (enemy.Prefab.GetComponent<EnemyDefinitionApplier>() == null)
                        yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"Prefab for '{enemy.DisplayName}' has no EnemyDefinitionApplier.", enemy.Prefab);
                    if (enemy.Prefab.GetComponent<EnemyScalingComponent>() == null)
                        yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"Prefab for '{enemy.DisplayName}' has no EnemyScalingComponent.", enemy.Prefab);
                }
                if (enemy.MaxHealth <= 0)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{enemy.DisplayName}' MaxHealth must be greater than zero.", enemy);
                if (enemy.MinWave < 1)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{enemy.DisplayName}' MinWave should be at least 1.", enemy);
                if (!IsRegisteredAnywhere(enemy))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Info, DisplayName, $"'{enemy.DisplayName}' is not registered in any territory pool.", enemy);
            }
        }
    }
}
#endif
