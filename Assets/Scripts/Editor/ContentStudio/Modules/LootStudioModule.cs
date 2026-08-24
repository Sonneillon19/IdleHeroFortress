#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Territories;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class LootStudioModule : IContentStudioModule
    {
        private string tableName = "New Loot Table";
        private string tableId = "loot_table_new";
        private string search = string.Empty;
        private LootSelectionMode selectionMode = LootSelectionMode.WeightedExclusive;
        private int minimumRolls = 1;
        private int maximumRolls = 1;
        private bool allowDuplicates = true;
        private Vector2 scroll;

        public string Id => "loot";
        public string DisplayName => "Loot";
        public int SortOrder => 400;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
        }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Loot Table", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates a LootTable shell. Add LootEntry payloads to the generated asset and run Validation Center before assigning it to a territory.",
                UnityEditor.MessageType.Info);

            tableName = EditorGUILayout.TextField("Display Name", tableName);
            tableId = EditorGUILayout.TextField("Table Id", tableId);
            selectionMode = (LootSelectionMode)EditorGUILayout.EnumPopup("Selection Mode", selectionMode);
            minimumRolls = Mathf.Max(1, EditorGUILayout.IntField("Minimum Rolls", minimumRolls));
            maximumRolls = Mathf.Max(minimumRolls, EditorGUILayout.IntField("Maximum Rolls", maximumRolls));
            allowDuplicates = EditorGUILayout.Toggle("Allow Duplicates", allowDuplicates);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Generate Id", GUILayout.Width(110)))
            {
                tableId = ContentStudioAssetUtility.ToStableId("loot_table", tableName);
            }

            using (new EditorGUI.DisabledScope(
                       string.IsNullOrWhiteSpace(tableName) ||
                       string.IsNullOrWhiteSpace(tableId)))
            {
                if (GUILayout.Button("Create Loot Table", GUILayout.Height(30)))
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
            string normalizedId = tableId?.Trim();

            if (FindById(normalizedId) != null)
            {
                context.Notify("Loot Table Id already exists.", MessageType.Error);
                return;
            }

            string safeName = ContentStudioAssetUtility.SanitizeFileName(tableName, "NewLootTable");
            string folder = ContentStudioAssetUtility.CreateContentFolder(
                context.Settings.LootRoot,
                safeName,
                context.Settings.CreateSupportFolders);
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/Definitions/{safeName}.asset");

            LootTable table = ScriptableObject.CreateInstance<LootTable>();
            AssetDatabase.CreateAsset(table, path);

            SerializedObject serializedTable = new SerializedObject(table);
            SerializedProperty tableIdProperty = serializedTable.FindProperty("tableId");
            SerializedProperty displayNameProperty = serializedTable.FindProperty("displayName");
            SerializedProperty selectionModeProperty = serializedTable.FindProperty("selectionMode");
            SerializedProperty minimumRollsProperty = serializedTable.FindProperty("minimumRolls");
            SerializedProperty maximumRollsProperty = serializedTable.FindProperty("maximumRolls");
            SerializedProperty duplicatesProperty = serializedTable.FindProperty("allowDuplicateResults");

            if (tableIdProperty == null ||
                displayNameProperty == null ||
                selectionModeProperty == null ||
                minimumRollsProperty == null ||
                maximumRollsProperty == null ||
                duplicatesProperty == null)
            {
                AssetDatabase.DeleteAsset(path);
                context.Notify(
                    "Could not initialize LootTable because one or more serialized fields were not found.",
                    MessageType.Error);
                return;
            }

            tableIdProperty.stringValue = normalizedId;
            displayNameProperty.stringValue = tableName.Trim();
            selectionModeProperty.enumValueIndex = GetEnumIndex(selectionMode);
            minimumRollsProperty.intValue = minimumRolls;
            maximumRollsProperty.intValue = maximumRolls;
            duplicatesProperty.boolValue = allowDuplicates;

            serializedTable.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(table, context.Settings);
            context.Notify("Loot Table created. Add entries on the asset.", MessageType.Success);
        }

        private void Browse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Loot Tables", EditorStyles.boldLabel);
            search = EditorGUILayout.TextField("Search", search);

            scroll = EditorGUILayout.BeginScrollView(
                scroll,
                GUILayout.MinHeight(220),
                GUILayout.MaxHeight(390));

            foreach (string guid in AssetDatabase.FindAssets("t:LootTable"))
            {
                LootTable table = AssetDatabase.LoadAssetAtPath<LootTable>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (table == null)
                {
                    continue;
                }

                string haystack = $"{table.DisplayName} {table.TableId}";
                if (!string.IsNullOrWhiteSpace(search) &&
                    haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField(
                    $"{table.DisplayName} [{table.TableId}] Entries: {table.Entries?.Count ?? 0}");

                if (GUILayout.Button("Open", GUILayout.Width(48)))
                {
                    Selection.activeObject = table;
                }

                if (GUILayout.Button("Duplicate", GUILayout.Width(70)))
                {
                    Duplicate(context, table);
                }

                if (GUILayout.Button("Delete", GUILayout.Width(52)))
                {
                    Delete(context, table);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private static void Duplicate(ContentStudioContext context, LootTable source)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string sourceDirectory = System.IO.Path.GetDirectoryName(sourcePath) ?? "Assets";
            string destinationPath = AssetDatabase.GenerateUniqueAssetPath(
                System.IO.Path.Combine(sourceDirectory, source.name + "Copy.asset").Replace('\\', '/'));

            if (!AssetDatabase.CopyAsset(sourcePath, destinationPath))
            {
                context.Notify("Could not duplicate Loot Table.", MessageType.Error);
                return;
            }

            LootTable copy = AssetDatabase.LoadAssetAtPath<LootTable>(destinationPath);
            if (copy == null)
            {
                context.Notify("Loot Table copy could not be loaded.", MessageType.Error);
                return;
            }

            SerializedObject serializedCopy = new SerializedObject(copy);
            SerializedProperty displayNameProperty = serializedCopy.FindProperty("displayName");
            SerializedProperty tableIdProperty = serializedCopy.FindProperty("tableId");

            string copyDisplayName = source.DisplayName + " Copy";
            string copyId = CreateUniqueId(copyDisplayName);

            if (displayNameProperty != null)
            {
                displayNameProperty.stringValue = copyDisplayName;
            }

            if (tableIdProperty != null)
            {
                tableIdProperty.stringValue = copyId;
            }

            serializedCopy.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
            context.Notify("Loot Table duplicated.", MessageType.Success);
        }

        private static void Delete(ContentStudioContext context, LootTable table)
        {
            if (context.Settings.ConfirmDestructiveActions &&
                !EditorUtility.DisplayDialog(
                    "Delete Loot Table",
                    $"Delete '{table.DisplayName}'? Territory references will be cleared.",
                    "Delete",
                    "Cancel"))
            {
                return;
            }

            ClearTerritoryReferences(table);

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(table));
            AssetDatabase.SaveAssets();
            context.Notify("Loot Table deleted and territory references cleared.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static void ClearTerritoryReferences(LootTable table)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TerritoryDefinition"))
            {
                TerritoryDefinition territory = AssetDatabase.LoadAssetAtPath<TerritoryDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (territory == null)
                {
                    continue;
                }

                bool changed = false;

                if (territory.EncounterLootTable == table)
                {
                    territory.EncounterLootTable = null;
                    changed = true;
                }

                if (territory.BossBonusLootTable == table)
                {
                    territory.BossBonusLootTable = null;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(territory);
                }
            }
        }

        private static int GetEnumIndex(LootSelectionMode mode)
        {
            string[] enumNames = Enum.GetNames(typeof(LootSelectionMode));
            string selectedName = mode.ToString();

            for (int i = 0; i < enumNames.Length; i++)
            {
                if (string.Equals(enumNames[i], selectedName, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return 0;
        }

        private static string CreateUniqueId(string displayName)
        {
            string id = ContentStudioAssetUtility.ToStableId("loot_table", displayName);
            int suffix = 2;

            while (FindById(id) != null)
            {
                id = ContentStudioAssetUtility.ToStableId(
                    "loot_table",
                    displayName + " " + suffix++);
            }

            return id;
        }

        private static LootTable FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:LootTable"))
            {
                LootTable table = AssetDatabase.LoadAssetAtPath<LootTable>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (table != null &&
                    string.Equals(table.TableId, id, StringComparison.OrdinalIgnoreCase))
                {
                    return table;
                }
            }

            return null;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, LootTable> ids =
                new Dictionary<string, LootTable>(StringComparer.OrdinalIgnoreCase);

            foreach (string guid in AssetDatabase.FindAssets("t:LootTable"))
            {
                LootTable table = AssetDatabase.LoadAssetAtPath<LootTable>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (table == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(table.TableId))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"'{table.name}' has no TableId.",
                        table);
                }
                else if (ids.TryGetValue(table.TableId, out LootTable duplicate))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"Duplicate TableId '{table.TableId}' in '{duplicate.name}' and '{table.name}'.",
                        table);
                }
                else
                {
                    ids.Add(table.TableId, table);
                }

                if (table.Entries == null || table.Entries.Count == 0)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Warning,
                        DisplayName,
                        $"'{table.DisplayName}' has no entries.",
                        table);
                    continue;
                }

                foreach (LootEntry entry in table.Entries)
                {
                    if (entry == null || entry.LootDefinition == null)
                    {
                        yield return new ContentStudioValidationIssue(
                            ContentStudioValidationSeverity.Error,
                            DisplayName,
                            $"'{table.DisplayName}' contains an entry without LootDefinition.",
                            table);
                        continue;
                    }

                    if (!entry.LootDefinition.IsValid)
                    {
                        yield return new ContentStudioValidationIssue(
                            ContentStudioValidationSeverity.Error,
                            DisplayName,
                            $"'{table.DisplayName}' references invalid loot '{entry.LootDefinition.name}'.",
                            entry.LootDefinition);
                    }

                    if (table.SelectionMode == LootSelectionMode.WeightedExclusive && entry.Weight <= 0f)
                    {
                        yield return new ContentStudioValidationIssue(
                            ContentStudioValidationSeverity.Warning,
                            DisplayName,
                            $"'{table.DisplayName}' contains a zero-weight entry.",
                            table);
                    }

                    if (entry.DropChance <= 0f)
                    {
                        yield return new ContentStudioValidationIssue(
                            ContentStudioValidationSeverity.Warning,
                            DisplayName,
                            $"'{table.DisplayName}' contains a 0% drop-chance entry.",
                            table);
                    }
                }
            }
        }
    }
}
#endif
