#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public sealed class ContentStudioWindow : EditorWindow
    {
        private const float SidebarWidth = 220f;
        private const float ToolbarHeight = 38f;
        private const float StatusHeight = 26f;

        private readonly List<IContentStudioModule> modules = new();
        private ContentStudioContext context;
        private IContentStudioModule selectedModule;
        private Vector2 sidebarScroll;
        private Vector2 contentScroll;
        private string notification = "Ready";
        private MessageType notificationType = MessageType.Info;

        [MenuItem("Tools/Idle Hero Fortress/Content Studio")]
        public static void Open()
        {
            ContentStudioWindow window = GetWindow<ContentStudioWindow>();
            window.titleContent = new GUIContent("IHF Content Studio");
            window.minSize = new Vector2(980f, 640f);
            window.Show();
        }

        private void OnEnable()
        {
            RebuildModules();
        }

        private void RebuildModules()
        {
            modules.Clear();
            modules.AddRange(ContentStudioModuleRegistry.CreateDefaultModules());

            ContentStudioSettings settings = ContentStudioSettingsProvider.GetOrCreate();
            context = new ContentStudioContext(settings, Notify)
            {
                Modules = modules
            };

            if (selectedModule == null || !modules.Contains(selectedModule))
                SelectModule(modules.Count > 0 ? modules[0] : null);
        }

        private void OnGUI()
        {
            if (context == null)
                RebuildModules();

            DrawToolbar();

            Rect body = new Rect(
                0f,
                ToolbarHeight,
                position.width,
                Mathf.Max(0f, position.height - ToolbarHeight - StatusHeight));

            GUILayout.BeginArea(body);
            EditorGUILayout.BeginHorizontal();
            DrawSidebar();
            DrawContent();
            EditorGUILayout.EndHorizontal();
            GUILayout.EndArea();

            DrawStatusBar();
        }

        private void DrawToolbar()
        {
            GUILayout.BeginArea(new Rect(0f, 0f, position.width, ToolbarHeight), EditorStyles.toolbar);
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Idle Hero Fortress Content Studio", EditorStyles.boldLabel, GUILayout.Width(260f));
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70f)))
            {
                AssetDatabase.Refresh();
                Repaint();
                Notify("Asset database refreshed.", MessageType.Success);
            }

            if (GUILayout.Button("Validate Project", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                IContentStudioModule validation = modules.Find(m => m.Id == "validation");
                SelectModule(validation);
            }

            EditorGUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawSidebar()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(SidebarWidth));
            GUILayout.Space(6f);
            GUILayout.Label("CONTENT", EditorStyles.miniBoldLabel);
            sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);

            foreach (IContentStudioModule module in modules)
            {
                using (new EditorGUI.DisabledScope(!module.IsEnabled))
                {
                    bool selected = selectedModule == module;
                    GUIStyle style = selected ? EditorStyles.miniButtonMid : EditorStyles.miniButton;
                    string label = module.IsEnabled ? module.DisplayName : $"{module.DisplayName} (Disabled)";
                    if (GUILayout.Button(label, style, GUILayout.Height(30f)))
                        SelectModule(module);
                }

                if (!module.IsEnabled && !string.IsNullOrWhiteSpace(module.DisabledReason))
                    GUILayout.Label(module.DisabledReason, EditorStyles.miniLabel);
            }

            GUILayout.Space(12f);
            GUILayout.Label("FUTURE MODULES", EditorStyles.miniBoldLabel);
            DrawFutureLabel("Territories");
            DrawFutureLabel("Loot");
            DrawFutureLabel("Missions");
            DrawFutureLabel("Forge");
            DrawFutureLabel("Pets");
            DrawFutureLabel("Relics");
            DrawFutureLabel("Mounts");

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private static void DrawFutureLabel(string label)
        {
            using (new EditorGUI.DisabledScope(true))
                GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Height(24f));
        }

        private void DrawContent()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            contentScroll = EditorGUILayout.BeginScrollView(contentScroll);

            if (selectedModule == null)
            {
                EditorGUILayout.HelpBox("No Content Studio module is registered.", UnityEditor.MessageType.Warning);
            }
            else
            {
                GUILayout.Space(8f);
                GUILayout.Label(selectedModule.DisplayName, EditorStyles.largeLabel);
                GUILayout.Space(4f);
                selectedModule.DrawGUI(context);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawStatusBar()
        {
            Rect rect = new Rect(0f, position.height - StatusHeight, position.width, StatusHeight);
            GUILayout.BeginArea(rect, EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(GetNotificationPrefix(), GUILayout.Width(72f));
            GUILayout.Label(notification, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            GUILayout.Label(selectedModule != null ? selectedModule.DisplayName : "No Module", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private string GetNotificationPrefix()
        {
            return notificationType switch
            {
                MessageType.Success => "SUCCESS",
                MessageType.Warning => "WARNING",
                MessageType.Error => "ERROR",
                _ => "INFO"
            };
        }

        private void SelectModule(IContentStudioModule module)
        {
            if (module == null || !module.IsEnabled)
                return;

            selectedModule = module;
            contentScroll = Vector2.zero;
            selectedModule.OnSelected(context);
            Repaint();
        }

        private void Notify(string message, MessageType type)
        {
            notification = string.IsNullOrWhiteSpace(message) ? "Ready" : message;
            notificationType = type;
            Repaint();
        }
    }
}
#endif
