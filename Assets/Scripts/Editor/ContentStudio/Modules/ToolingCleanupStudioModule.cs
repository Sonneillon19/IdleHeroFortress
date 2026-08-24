#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class ToolingCleanupStudioModule : IContentStudioModule
    {
        public string Id => "tooling_cleanup";
        public string DisplayName => "Tooling Cleanup";
        public int SortOrder => 900;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
        }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.HelpBox(
                "Scene cleanup is intentionally manual. Content Studio reports what is obsolete but does not delete scene objects automatically.",
                UnityEditor.MessageType.Info);

            EditorGUILayout.LabelField("Safe to remove after prior QA", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "• EquipmentRarityDebugHarness\n" +
                "• EquipmentServiceDebugHarness\n" +
                "• TerritoryPrestigeDebugHarness");

            GUILayout.Space(8);

            EditorGUILayout.LabelField("Keep temporarily", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "• ForgeDebugHarness\n" +
                "• LootServiceDebugHarness\n" +
                "• LootPresentationDebugHarness\n" +
                "• MissionDebugReporter\n" +
                "• HeroStateDebugMonitor");

            GUILayout.Space(8);

            EditorGUILayout.LabelField("Why keep them?", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Their full runtime operations have not yet been replaced by Developer Console modules. " +
                "Remove them only when the corresponding runtime tooling exists.",
                EditorStyles.wordWrappedLabel);
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            yield break;
        }
    }
}
#endif
