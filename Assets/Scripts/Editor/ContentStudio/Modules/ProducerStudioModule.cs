#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Economy.Producers;
using IdleHeroFortress.Economy.Resources;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class ProducerStudioModule : IContentStudioModule
    {
        private const string DatabaseList = "producers";
        private string displayName = "New Miner";
        private string producerId = "new_miner";
        private string description = string.Empty;
        private string buildingId = "mine";
        private int tier = 1;
        private Sprite icon;
        private Sprite lockedIcon;
        private ResourceType resourceType = ResourceType.Gold;
        private float baseProduction = 1f;
        private float productionGrowth = 0.2f;
        private ResourceType upgradeResource = ResourceType.Gold;
        private int baseUpgradeCost = 25;
        private float upgradeGrowth = 1.35f;
        private int extraCostPerLevelAfter100;
        private int maxLevel = Progression.UpgradeBatch.MaxCharacterLevel;
        private bool startsUnlocked;
        private ResourceType unlockResource = ResourceType.Gold;
        private int unlockCost = 100;

        public string Id => "producers";
        public string DisplayName => "Producers";
        public int SortOrder => 175;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;
        public void OnSelected(ContentStudioContext context) { }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Producer", EditorStyles.boldLabel);
            displayName = EditorGUILayout.TextField("Display Name", displayName);
            producerId = EditorGUILayout.TextField("Producer Id", producerId);
            if (GUILayout.Button("Generate Id", GUILayout.Width(110f)))
                producerId = ContentStudioAssetUtility.ToStableId(string.Empty, displayName);
            description = EditorGUILayout.TextField("Description", description);
            buildingId = EditorGUILayout.TextField(new GUIContent("Building Id", "Use 'mine' for Mine."), buildingId);
            tier = Mathf.Max(1, EditorGUILayout.IntField("Tier", tier));
            icon = ContentStudioAssetUtility.DrawSpriteField("Icon", icon);
            lockedIcon = ContentStudioAssetUtility.DrawSpriteField("Locked Icon (Optional)", lockedIcon);

            EditorGUILayout.LabelField("Production", EditorStyles.boldLabel);
            resourceType = (ResourceType)EditorGUILayout.EnumPopup("Produces", resourceType);
            baseProduction = Mathf.Max(0f, EditorGUILayout.FloatField("Base Amount per Second", baseProduction));
            productionGrowth = Mathf.Max(0f, EditorGUILayout.FloatField("Growth per Level", productionGrowth));
            upgradeResource = (ResourceType)EditorGUILayout.EnumPopup("Upgrade Cost Resource", upgradeResource);
            baseUpgradeCost = Mathf.Max(1, EditorGUILayout.IntField("Base Upgrade Cost", baseUpgradeCost));
            upgradeGrowth = Mathf.Max(1f, EditorGUILayout.FloatField("Upgrade Cost Multiplier", upgradeGrowth));
            extraCostPerLevelAfter100 = Mathf.Max(0, EditorGUILayout.IntField("Extra Cost per Level After 100", extraCostPerLevelAfter100));
            maxLevel = Mathf.Clamp(EditorGUILayout.IntField("Max Level", maxLevel), 1, Progression.UpgradeBatch.MaxCharacterLevel);
            startsUnlocked = EditorGUILayout.Toggle("Starts Unlocked", startsUnlocked);
            unlockResource = (ResourceType)EditorGUILayout.EnumPopup("Unlock Cost Resource", unlockResource);
            unlockCost = Mathf.Max(0, EditorGUILayout.IntField("Unlock Cost", unlockCost));

            ProducerDatabase database = context.Settings.ProducerDatabase;
            if (database == null)
                EditorGUILayout.HelpBox("Assign the gameplay Producer Database in Project Settings.", UnityEditor.MessageType.Warning);

            using (new EditorGUI.DisabledScope(database == null || string.IsNullOrWhiteSpace(producerId) ||
                string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(buildingId)))
            {
                if (GUILayout.Button("Create and Register Producer", GUILayout.Height(30f)))
                    CreateProducer(context, database);
            }

            if (database == null)
                return;

            GUILayout.Space(16f);
            EditorGUILayout.LabelField("Registered Producers", EditorStyles.boldLabel);
            foreach (ProducerDefinition producer in database.Producers)
            {
                if (producer == null)
                    continue;

                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"{producer.DisplayName} [{producer.BuildingId}]");
                    if (GUILayout.Button("Open", GUILayout.Width(60f)))
                        Selection.activeObject = producer;
                }
            }
        }

        private void CreateProducer(ContentStudioContext context, ProducerDatabase database)
        {
            string id = producerId.Trim();
            foreach (string guid in AssetDatabase.FindAssets("t:ProducerDefinition"))
            {
                ProducerDefinition existing = AssetDatabase.LoadAssetAtPath<ProducerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (existing != null && string.Equals(existing.ProducerId, id, StringComparison.OrdinalIgnoreCase))
                {
                    context.Notify($"Producer Id '{id}' already exists.", MessageType.Error);
                    return;
                }
            }

            string safeName = ContentStudioAssetUtility.SanitizeFileName(displayName, "NewProducer");
            string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.ProducersRoot, safeName, context.Settings.CreateSupportFolders);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");
            ProducerDefinition producer = ScriptableObject.CreateInstance<ProducerDefinition>();
            SerializedObject serialized = new(producer);
            serialized.FindProperty("producerId").stringValue = id;
            serialized.FindProperty("displayName").stringValue = displayName.Trim();
            serialized.FindProperty("description").stringValue = description;
            serialized.FindProperty("buildingId").stringValue = buildingId.Trim();
            serialized.FindProperty("tier").intValue = tier;
            serialized.FindProperty("icon").objectReferenceValue = icon;
            serialized.FindProperty("lockedIcon").objectReferenceValue = lockedIcon;
            Array resources = Enum.GetValues(typeof(ResourceType));
            serialized.FindProperty("resourceType").enumValueIndex = Array.IndexOf(resources, resourceType);
            serialized.FindProperty("baseProductionPerSecond").floatValue = baseProduction;
            serialized.FindProperty("productionGrowthPerLevel").floatValue = productionGrowth;
            serialized.FindProperty("upgradeCostResource").enumValueIndex = Array.IndexOf(resources, upgradeResource);
            serialized.FindProperty("baseUpgradeCost").intValue = baseUpgradeCost;
            serialized.FindProperty("upgradeCostGrowth").floatValue = upgradeGrowth;
            serialized.FindProperty("extraCostPerLevelAfter100").intValue = extraCostPerLevelAfter100;
            serialized.FindProperty("maxLevel").intValue = maxLevel;
            serialized.FindProperty("startsUnlocked").boolValue = startsUnlocked;
            serialized.FindProperty("unlockCostResource").enumValueIndex = Array.IndexOf(resources, unlockResource);
            serialized.FindProperty("unlockCost").intValue = unlockCost;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(producer, path);
            ContentStudioDatabaseUtility.AddReference(database, DatabaseList, producer, "Register Producer");
            AssetDatabase.SaveAssets();
            ContentStudioAssetUtility.PingAndSelect(producer, context.Settings);
            context.Notify($"Producer '{producer.DisplayName}' created and registered.", MessageType.Success);
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            ProducerDatabase database = context.Settings.ProducerDatabase;
            if (database == null)
                yield break;

            foreach (ProducerDefinition producer in database.Producers)
            {
                if (producer != null && producer.Icon == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName,
                        $"'{producer.DisplayName}' has no icon yet.", producer);
            }
        }
    }
}
#endif
