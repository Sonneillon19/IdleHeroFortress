#if UNITY_EDITOR
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Enemies;
using IdleHeroFortress.Equipment;
using IdleHeroFortress.Loot;
using IdleHeroFortress.Progression.Territories;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class DashboardStudioModule : IContentStudioModule
    {
        public string Id => "dashboard";
        public string DisplayName => "Dashboard";
        public int SortOrder => 0;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context) { }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.HelpBox(
                "Production dashboard for Idle Hero Fortress. Create content in Studio, test it in Developer Console, then validate before commit.",
                UnityEditor.MessageType.Info);

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("Project Content", EditorStyles.boldLabel);
            DrawCount<HeroDefinition>("Heroes");
            DrawCount<EnemyDefinition>("Enemies / Bosses");
            DrawCount<EquipmentDefinition>("Equipment");
            DrawCount<TerritoryDefinition>("Territories");
            DrawCount<LootTable>("Loot Tables");
            DrawCount<MissionDefinition>("Missions");

            GUILayout.Space(12f);
            EditorGUILayout.LabelField("Workflow", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("1. Create", "Content Studio");
            EditorGUILayout.LabelField("2. Test", "Developer Console");
            EditorGUILayout.LabelField("3. Balance", "Runtime + definitions");
            EditorGUILayout.LabelField("4. Validate", "Validation Center");
            EditorGUILayout.LabelField("5. Commit", "Version control");
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            yield break;
        }

        private static void DrawCount<T>(string label) where T : Object
        {
            string filter = $"t:{typeof(T).Name}";
            int count = AssetDatabase.FindAssets(filter).Length;
            EditorGUILayout.LabelField(label, count.ToString());
        }
    }
}
#endif
