#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Progression.Territories;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class TerritoryStudioModule : IContentStudioModule
    {
        private string displayName = "New Territory";
        private string territoryId = "territory_new";
        private string description = string.Empty;
        private bool startsUnlocked;
        private int bossInterval = 100;
        private int baseEnemies = 3;
        private int maxEnemies = 50;
        private float bossTime = 30f;
        private string search = string.Empty;
        private Vector2 scroll;

        public string Id => "territories";
        public string DisplayName => "Territories";
        public int SortOrder => 300;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
        }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Territory", EditorStyles.boldLabel);

            displayName = EditorGUILayout.TextField("Display Name", displayName);
            territoryId = EditorGUILayout.TextField("Territory Id", territoryId);
            description = EditorGUILayout.TextField("Description", description);
            startsUnlocked = EditorGUILayout.Toggle("Starts Unlocked", startsUnlocked);
            bossInterval = Mathf.Max(2, EditorGUILayout.IntField("Boss Interval", bossInterval));
            baseEnemies = Mathf.Max(1, EditorGUILayout.IntField("Base Enemies / Wave", baseEnemies));
            maxEnemies = Mathf.Max(baseEnemies, EditorGUILayout.IntField("Max Enemies / Wave", maxEnemies));
            bossTime = Mathf.Max(1f, EditorGUILayout.FloatField("Boss Time Limit", bossTime));

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Generate Id", GUILayout.Width(110)))
            {
                territoryId = ContentStudioAssetUtility.ToStableId("territory", displayName);
            }

            using (new EditorGUI.DisabledScope(
                       string.IsNullOrWhiteSpace(displayName) ||
                       string.IsNullOrWhiteSpace(territoryId)))
            {
                if (GUILayout.Button("Create Territory", GUILayout.Height(30)))
                {
                    Create(context);
                }
            }

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(16);
            Browse(context);
        }

        private void Create(ContentStudioContext context)
        {
            string normalizedId = territoryId?.Trim();

            if (FindById(normalizedId) != null)
            {
                context.Notify("Territory Id already exists.", MessageType.Error);
                return;
            }

            string safeName = ContentStudioAssetUtility.SanitizeFileName(
                displayName,
                "NewTerritory");
            string folder = ContentStudioAssetUtility.CreateContentFolder(
                context.Settings.TerritoriesRoot,
                safeName,
                context.Settings.CreateSupportFolders);
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/Definitions/{safeName}Definition.asset");

            TerritoryDefinition territory = ScriptableObject.CreateInstance<TerritoryDefinition>();
            territory.TerritoryId = normalizedId;
            territory.DisplayName = displayName.Trim();
            territory.Description = description;
            territory.StartsUnlocked = startsUnlocked;
            territory.BossInterval = bossInterval;
            territory.BaseEnemiesPerWave = baseEnemies;
            territory.MaxEnemiesPerWave = maxEnemies;
            territory.BossTimeLimitSeconds = bossTime;

            AssetDatabase.CreateAsset(territory, path);
            EditorUtility.SetDirty(territory);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(territory, context.Settings);
            context.Notify(
                $"Territory '{territory.DisplayName}' created.",
                MessageType.Success);
        }

        private void Browse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Territories", EditorStyles.boldLabel);
            search = EditorGUILayout.TextField("Search", search);

            scroll = EditorGUILayout.BeginScrollView(
                scroll,
                GUILayout.MinHeight(220),
                GUILayout.MaxHeight(390));

            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (territory == null)
                {
                    continue;
                }

                string haystack = $"{territory.DisplayName} {territory.TerritoryId}";
                if (!string.IsNullOrWhiteSpace(search) &&
                    haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField(
                    $"{territory.DisplayName} [{territory.TerritoryId}] " +
                    $"N:{territory.NormalEnemies?.Count ?? 0} " +
                    $"E:{territory.EliteEnemies?.Count ?? 0} " +
                    $"B:{territory.Bosses?.Count ?? 0}");

                if (GUILayout.Button("Open", GUILayout.Width(48)))
                {
                    Selection.activeObject = territory;
                }

                if (GUILayout.Button("Duplicate", GUILayout.Width(70)))
                {
                    Duplicate(context, territory);
                }

                if (GUILayout.Button("Delete", GUILayout.Width(52)))
                {
                    Delete(context, territory);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private static void Duplicate(ContentStudioContext context, TerritoryDefinition source)
        {
            string copyDisplayName = source.DisplayName + " Copy";
            string copyId = CreateUniqueId(copyDisplayName);

            string sourcePath = AssetDatabase.GetAssetPath(source);
            string sourceDirectory = System.IO.Path.GetDirectoryName(sourcePath) ?? "Assets";
            string fileName = System.IO.Path.GetFileNameWithoutExtension(sourcePath) + "Copy.asset";
            string destinationPath = AssetDatabase.GenerateUniqueAssetPath(
                System.IO.Path.Combine(sourceDirectory, fileName).Replace('\\', '/'));

            if (!AssetDatabase.CopyAsset(sourcePath, destinationPath))
            {
                context.Notify("Could not duplicate territory.", MessageType.Error);
                return;
            }

            TerritoryDefinition copy = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(destinationPath);
            if (copy == null)
            {
                context.Notify("Territory copy could not be loaded.", MessageType.Error);
                return;
            }

            copy.TerritoryId = copyId;
            copy.DisplayName = copyDisplayName;
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
            context.Notify(
                "Territory duplicated. Review enemy pools, loot and Legacy Tree before use.",
                MessageType.Success);
        }

        private static void Delete(ContentStudioContext context, TerritoryDefinition territory)
        {
            if (context.Settings.ConfirmDestructiveActions &&
                !EditorUtility.DisplayDialog(
                    "Delete Territory",
                    $"Delete '{territory.DisplayName}' definition?",
                    "Delete",
                    "Cancel"))
            {
                return;
            }

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(territory));
            AssetDatabase.SaveAssets();
            context.Notify("Territory definition deleted.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static string CreateUniqueId(string displayName)
        {
            string id = ContentStudioAssetUtility.ToStableId("territory", displayName);
            int suffix = 2;

            while (FindById(id) != null)
            {
                id = ContentStudioAssetUtility.ToStableId(
                    "territory",
                    displayName + " " + suffix++);
            }

            return id;
        }

        private static TerritoryDefinition FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (territory != null &&
                    string.Equals(territory.TerritoryId, id, StringComparison.OrdinalIgnoreCase))
                {
                    return territory;
                }
            }

            return null;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, TerritoryDefinition> ids =
                new Dictionary<string, TerritoryDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (territory == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(territory.TerritoryId))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"'{territory.name}' has no TerritoryId.",
                        territory);
                }
                else if (ids.TryGetValue(territory.TerritoryId, out TerritoryDefinition duplicate))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"Duplicate TerritoryId '{territory.TerritoryId}' in '{duplicate.name}' and '{territory.name}'.",
                        territory);
                }
                else
                {
                    ids.Add(territory.TerritoryId, territory);
                }

                if (territory.NormalEnemies == null || territory.NormalEnemies.Count == 0)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"'{territory.DisplayName}' has no normal enemies.",
                        territory);
                }

                if (territory.Bosses == null || territory.Bosses.Count == 0)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Warning,
                        DisplayName,
                        $"'{territory.DisplayName}' has no bosses.",
                        territory);
                }

                if (territory.LegacyTree == null)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Warning,
                        DisplayName,
                        $"'{territory.DisplayName}' has no Legacy Tree.",
                        territory);
                }

                if (territory.EncounterLootTable == null)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Warning,
                        DisplayName,
                        $"'{territory.DisplayName}' has no Encounter Loot Table; compatibility fallback will be used.",
                        territory);
                }
            }
        }
    }
}
#endif
