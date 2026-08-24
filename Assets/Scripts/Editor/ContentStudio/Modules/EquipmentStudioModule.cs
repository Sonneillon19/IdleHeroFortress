#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Equipment;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class EquipmentStudioModule : IContentStudioModule
    {
        private string displayName = "New Equipment";
        private string equipmentId = "equipment_new_equipment";
        private string description = string.Empty;
        private EquipmentSlot slot = EquipmentSlot.Weapon;
        private EquipmentRarity rarity = EquipmentRarity.Common;
        private int maxLevel = 100;
        private EquipmentStatType statType = EquipmentStatType.DamageFlat;
        private float statValue = 10f;
        private int minimumAffixes;
        private int maximumAffixes = 1;
        private Sprite icon;
        private string search = string.Empty;
        private Vector2 browseScroll;

        public string Id => "equipment";
        public string DisplayName => "Equipment";
        public int SortOrder => 200;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;
        public void OnSelected(ContentStudioContext context) { }

        public void DrawGUI(ContentStudioContext context)
        {
            DrawCreate(context);
            GUILayout.Space(16f);
            DrawBrowse(context);
        }

        private void DrawCreate(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Equipment", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Creates an EquipmentDefinition and registers it in EquipmentDatabase when configured. One base stat can be initialized here; additional stats and affix pools remain data-driven on the asset.", UnityEditor.MessageType.Info);

            displayName = EditorGUILayout.TextField("Display Name", displayName);
            equipmentId = EditorGUILayout.TextField("Equipment Id", equipmentId);
            description = EditorGUILayout.TextField("Description", description);
            slot = (EquipmentSlot)EditorGUILayout.EnumPopup("Slot", slot);
            rarity = (EquipmentRarity)EditorGUILayout.EnumPopup("Base Rarity", rarity);
            maxLevel = Mathf.Max(1, EditorGUILayout.IntField("Max Level", maxLevel));
            statType = (EquipmentStatType)EditorGUILayout.EnumPopup("Initial Stat", statType);
            statValue = EditorGUILayout.FloatField("Initial Stat Value", statValue);
            minimumAffixes = Mathf.Max(0, EditorGUILayout.IntField("Minimum Affixes", minimumAffixes));
            maximumAffixes = Mathf.Max(minimumAffixes, EditorGUILayout.IntField("Maximum Affixes", maximumAffixes));
            icon = (Sprite)EditorGUILayout.ObjectField("Icon", icon, typeof(Sprite), false);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Generate Id", GUILayout.Width(110f)))
                equipmentId = ContentStudioAssetUtility.ToStableId("equipment", displayName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(equipmentId) || slot == EquipmentSlot.None))
            {
                if (GUILayout.Button("Create Equipment", GUILayout.Height(30f)))
                    CreateEquipment(context);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void CreateEquipment(ContentStudioContext context)
        {
            string normalizedId = equipmentId.Trim();
            if (FindById(normalizedId) != null)
            {
                context.Notify($"Equipment Id '{normalizedId}' already exists.", MessageType.Error);
                return;
            }

            string safeName = ContentStudioAssetUtility.SanitizeFileName(displayName, "NewEquipment");
            string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.EquipmentRoot, safeName, context.Settings.CreateSupportFolders);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");

            EquipmentDefinition definition = ScriptableObject.CreateInstance<EquipmentDefinition>();
            AssetDatabase.CreateAsset(definition, path);

            SerializedObject serialized = new(definition);
            serialized.FindProperty("equipmentId").stringValue = normalizedId;
            serialized.FindProperty("displayName").stringValue = displayName.Trim();
            serialized.FindProperty("description").stringValue = description ?? string.Empty;
            serialized.FindProperty("slot").enumValueIndex = Array.IndexOf(Enum.GetValues(typeof(EquipmentSlot)), slot);
            serialized.FindProperty("baseRarity").enumValueIndex = Array.IndexOf(Enum.GetValues(typeof(EquipmentRarity)), rarity);
            serialized.FindProperty("maxLevel").intValue = maxLevel;
            serialized.FindProperty("minimumAffixes").intValue = minimumAffixes;
            serialized.FindProperty("maximumAffixes").intValue = maximumAffixes;
            serialized.FindProperty("icon").objectReferenceValue = icon;

            SerializedProperty stats = serialized.FindProperty("baseStats");
            stats.ClearArray();
            if (statType != EquipmentStatType.None)
            {
                stats.InsertArrayElementAtIndex(0);
                SerializedProperty entry = stats.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("statType").enumValueIndex = Array.IndexOf(Enum.GetValues(typeof(EquipmentStatType)), statType);
                entry.FindPropertyRelative("value").floatValue = statValue;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            ContentStudioDatabaseUtility.AddReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", definition, "Register Equipment");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ContentStudioAssetUtility.PingAndSelect(definition, context.Settings);
            context.Notify($"Equipment '{definition.DisplayName}' created successfully.", MessageType.Success);
        }

        private void DrawBrowse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Equipment", EditorStyles.boldLabel);
            search = EditorGUILayout.TextField("Search", search);
            browseScroll = EditorGUILayout.BeginScrollView(browseScroll, GUILayout.MinHeight(220f), GUILayout.MaxHeight(390f));

            foreach (string guid in AssetDatabase.FindAssets("t:EquipmentDefinition"))
            {
                EquipmentDefinition item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null)
                    continue;
                string haystack = $"{item.DisplayName} {item.EquipmentId} {item.Slot} {item.BaseRarity}";
                if (!string.IsNullOrWhiteSpace(search) && haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{item.DisplayName}  [{item.EquipmentId}]  {item.Slot} / {item.BaseRarity}", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Ping", GUILayout.Width(45f))) EditorGUIUtility.PingObject(item);
                if (GUILayout.Button("Open", GUILayout.Width(45f))) Selection.activeObject = item;
                if (GUILayout.Button("Register", GUILayout.Width(62f)))
                {
                    bool changed = ContentStudioDatabaseUtility.AddReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", item, "Register Equipment");
                    context.Notify(changed ? "Equipment registered." : "Equipment was already registered or database is missing.", changed ? MessageType.Success : MessageType.Info);
                }
                if (GUILayout.Button("Duplicate", GUILayout.Width(68f))) Duplicate(context, item);
                if (GUILayout.Button("Delete", GUILayout.Width(50f))) Delete(context, item);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private static void Duplicate(ContentStudioContext context, EquipmentDefinition source)
        {
            string newName = source.DisplayName + " Copy";
            string newId = ContentStudioAssetUtility.ToStableId("equipment", newName);
            int suffix = 2;
            while (FindById(newId) != null)
                newId = ContentStudioAssetUtility.ToStableId("equipment", newName + " " + suffix++);

            EquipmentDefinition copy = ContentStudioDatabaseUtility.DuplicateScriptableObject(source, "equipmentId", newId, "displayName", newName);
            if (copy == null)
            {
                context.Notify("Could not duplicate equipment.", MessageType.Error);
                return;
            }
            ContentStudioDatabaseUtility.AddReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", copy, "Register Equipment Copy");
            ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
            context.Notify($"Created '{copy.DisplayName}'.", MessageType.Success);
        }

        private static void Delete(ContentStudioContext context, EquipmentDefinition item)
        {
            if (context.Settings.ConfirmDestructiveActions && !EditorUtility.DisplayDialog("Delete Equipment", $"Delete '{item.DisplayName}' definition? This cannot be undone through Content Studio.", "Delete", "Cancel"))
                return;

            ContentStudioDatabaseUtility.RemoveReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", item, "Unregister Equipment");
            string path = AssetDatabase.GetAssetPath(item);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();
            context.Notify("Equipment definition deleted.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static EquipmentDefinition FindById(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EquipmentDefinition"))
            {
                EquipmentDefinition item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && string.Equals(item.EquipmentId, id, StringComparison.OrdinalIgnoreCase))
                    return item;
            }
            return null;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, EquipmentDefinition> ids = new(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in AssetDatabase.FindAssets("t:EquipmentDefinition"))
            {
                EquipmentDefinition item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null) continue;

                if (string.IsNullOrWhiteSpace(item.EquipmentId))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{item.name}' has no EquipmentId.", item);
                else if (ids.TryGetValue(item.EquipmentId, out EquipmentDefinition duplicate))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"Duplicate EquipmentId '{item.EquipmentId}' in '{duplicate.name}' and '{item.name}'.", item);
                else ids.Add(item.EquipmentId, item);

                if (string.IsNullOrWhiteSpace(item.DisplayName))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{item.name}' has no DisplayName.", item);
                if (item.Slot == EquipmentSlot.None)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{item.DisplayName}' has Slot=None.", item);
                if (item.MaxLevel < 1)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{item.DisplayName}' has invalid MaxLevel.", item);

                if (context.Settings.EquipmentDatabase != null && !ContentStudioDatabaseUtility.ContainsReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", item))
                {
                    EquipmentDefinition captured = item;
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{item.DisplayName}' is not registered in EquipmentDatabase.", item,
                        () => ContentStudioDatabaseUtility.AddReference(context.Settings.EquipmentDatabase, "equipmentDefinitions", captured, "Register Missing Equipment"), "Register");
                }
            }

            if (context.Settings.EquipmentDatabase != null)
            {
                SerializedObject serialized = new(context.Settings.EquipmentDatabase);
                SerializedProperty list = serialized.FindProperty("equipmentDefinitions");
                for (int i = 0; list != null && i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, "EquipmentDatabase contains null entries.", context.Settings.EquipmentDatabase,
                            () => ContentStudioDatabaseUtility.RemoveNullEntries(context.Settings.EquipmentDatabase, "equipmentDefinitions", "Clean Equipment Database"), "Clean");
                }
            }
        }
    }
}
#endif
