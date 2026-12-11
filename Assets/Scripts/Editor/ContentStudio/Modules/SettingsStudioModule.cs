#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class SettingsStudioModule : IContentStudioModule
    {
        private Editor cachedEditor;

        public string Id => "settings";
        public string DisplayName => "Project Settings";
        public int SortOrder => 1000;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
            if (cachedEditor != null)
                Object.DestroyImmediate(cachedEditor);
            cachedEditor = UnityEditor.Editor.CreateEditor(context.Settings);
        }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.HelpBox("Configure roots, databases and template assets used by Content Studio. These settings are Editor-only.", UnityEditor.MessageType.Info);
            if (cachedEditor == null || cachedEditor.target != context.Settings)
                cachedEditor = UnityEditor.Editor.CreateEditor(context.Settings);
            cachedEditor.OnInspectorGUI();
            GUILayout.Space(8f);
            if (GUILayout.Button("Ping Settings Asset", GUILayout.Height(28f)))
            {
                Selection.activeObject = context.Settings;
                EditorGUIUtility.PingObject(context.Settings);
            }
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            if (context.Settings == null)
            {
                yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, "Content Studio settings are missing.");
                yield break;
            }

            if (context.Settings.HeroDatabase == null)
                yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, "Hero Database is not assigned. New heroes cannot be auto-registered.", context.Settings);
            if (context.Settings.EquipmentDatabase == null)
                yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, "Equipment Database is not assigned. New equipment cannot be auto-registered.", context.Settings);
            if (context.Settings.ProducerDatabase == null)
                yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, "Producer Database is not assigned. New producers cannot be registered.", context.Settings);
        }
    }
}
#endif
