#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class ValidationStudioModule : IContentStudioModule
    {
        private readonly List<ContentStudioValidationIssue> issues = new();
        private Vector2 scroll;
        private bool hasRun;

        public string Id => "validation";
        public string DisplayName => "Validation Center";
        public int SortOrder => 900;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context) => RunValidation(context);

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Validate Project", GUILayout.Height(30f), GUILayout.Width(140f)))
                RunValidation(context);
            GUILayout.Space(8f);
            if (hasRun)
            {
                int errors = issues.Count(i => i.Severity == ContentStudioValidationSeverity.Error);
                int warnings = issues.Count(i => i.Severity == ContentStudioValidationSeverity.Warning);
                int infos = issues.Count(i => i.Severity == ContentStudioValidationSeverity.Info);
                int fixable = issues.Count(i => i.CanFix);
                GUILayout.Label($"Errors: {errors}   Warnings: {warnings}   Info: {infos}   Fixable: {fixable}", EditorStyles.boldLabel);
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(8f);
            if (!hasRun)
            {
                EditorGUILayout.HelpBox("Run project validation to inspect registered Studio modules.", UnityEditor.MessageType.Info);
                return;
            }

            if (issues.Count == 0)
            {
                EditorGUILayout.HelpBox("No validation issues found.", UnityEditor.MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (ContentStudioValidationIssue issue in issues.OrderByDescending(i => i.Severity).ThenBy(i => i.Module).ThenBy(i => i.Message))
            {
                UnityEditor.MessageType type = issue.Severity switch
                {
                    ContentStudioValidationSeverity.Error => UnityEditor.MessageType.Error,
                    ContentStudioValidationSeverity.Warning => UnityEditor.MessageType.Warning,
                    _ => UnityEditor.MessageType.Info
                };

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(issue.Module, EditorStyles.miniBoldLabel);
                EditorGUILayout.HelpBox(issue.Message, type);
                EditorGUILayout.EndVertical();

                if (issue.Context != null)
                {
                    if (GUILayout.Button("Ping", GUILayout.Width(46f), GUILayout.Height(36f)))
                        EditorGUIUtility.PingObject(issue.Context);
                    if (GUILayout.Button("Select", GUILayout.Width(50f), GUILayout.Height(36f)))
                        Selection.activeObject = issue.Context;
                }

                if (issue.CanFix && GUILayout.Button(issue.FixLabel, GUILayout.Width(58f), GUILayout.Height(36f)))
                {
                    try
                    {
                        issue.FixAction.Invoke();
                        AssetDatabase.SaveAssets();
                        RunValidation(context);
                        context.Notify("Validation fix applied.", MessageType.Success);
                        GUIUtility.ExitGUI();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        context.Notify($"Fix failed: {ex.Message}", MessageType.Error);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void RunValidation(ContentStudioContext context)
        {
            issues.Clear();
            if (context?.Modules != null)
            {
                foreach (IContentStudioModule module in context.Modules)
                {
                    if (module == null || !module.IsEnabled || module == this)
                        continue;
                    IEnumerable<ContentStudioValidationIssue> moduleIssues = module.Validate(context);
                    if (moduleIssues != null)
                        issues.AddRange(moduleIssues.Where(issue => issue != null));
                }
            }

            hasRun = true;
            int errors = issues.Count(i => i.Severity == ContentStudioValidationSeverity.Error);
            int warnings = issues.Count(i => i.Severity == ContentStudioValidationSeverity.Warning);
            context.Notify(errors == 0 ? $"Validation completed: {warnings} warning(s), no errors." : $"Validation completed: {errors} error(s), {warnings} warning(s).",
                errors > 0 ? MessageType.Error : warnings > 0 ? MessageType.Warning : MessageType.Success);
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context) { yield break; }
    }
}
#endif
