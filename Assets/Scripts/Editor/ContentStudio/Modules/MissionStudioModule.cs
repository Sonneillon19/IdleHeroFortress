#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class MissionStudioModule : IContentStudioModule
    {
        private string missionName = "New Mission";
        private string missionId = "mission_new";
        private string description = string.Empty;
        private string targetId = string.Empty;
        private MissionType missionType = MissionType.Daily;
        private MissionResetType resetType = MissionResetType.Daily;
        private MissionObjectiveType objectiveType = MissionObjectiveType.KillEnemies;
        private double requiredAmount = 1d;
        private double rewardAmount = 100d;
        private string rewardId = "Gold";
        private string search = string.Empty;
        private Vector2 scroll;

        public string Id => "missions";
        public string DisplayName => "Missions";
        public int SortOrder => 500;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
        }

        public void DrawGUI(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Mission", EditorStyles.boldLabel);

            missionName = EditorGUILayout.TextField("Display Name", missionName);
            missionId = EditorGUILayout.TextField("Mission Id", missionId);
            description = EditorGUILayout.TextField("Description", description);
            missionType = (MissionType)EditorGUILayout.EnumPopup("Type", missionType);
            resetType = (MissionResetType)EditorGUILayout.EnumPopup("Reset", resetType);
            objectiveType = (MissionObjectiveType)EditorGUILayout.EnumPopup("Objective", objectiveType);
            targetId = EditorGUILayout.TextField("Target Id (optional)", targetId);
            requiredAmount = Math.Max(1d, EditorGUILayout.DoubleField("Required Amount", requiredAmount));
            rewardId = EditorGUILayout.TextField("Initial Reward Id", rewardId);
            rewardAmount = Math.Max(0d, EditorGUILayout.DoubleField("Initial Reward Amount", rewardAmount));

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Generate Id", GUILayout.Width(110)))
            {
                missionId = ContentStudioAssetUtility.ToStableId("mission", missionName);
            }

            using (new EditorGUI.DisabledScope(
                       string.IsNullOrWhiteSpace(missionName) ||
                       string.IsNullOrWhiteSpace(missionId)))
            {
                if (GUILayout.Button("Create Mission", GUILayout.Height(30)))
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
            string normalizedId = missionId?.Trim();

            if (FindById(normalizedId) != null)
            {
                context.Notify("Mission Id already exists.", MessageType.Error);
                return;
            }

            string safeName = ContentStudioAssetUtility.SanitizeFileName(
                missionName,
                "NewMission");
            string folder = ContentStudioAssetUtility.CreateContentFolder(
                context.Settings.MissionsRoot,
                safeName,
                context.Settings.CreateSupportFolders);
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/Definitions/{safeName}Definition.asset");

            MissionDefinition mission = ScriptableObject.CreateInstance<MissionDefinition>();
            mission.MissionId = normalizedId;
            mission.DisplayName = missionName.Trim();
            mission.Description = description;
            mission.MissionType = missionType;
            mission.ResetType = resetType;
            mission.ObjectiveType = objectiveType;
            mission.TargetId = targetId?.Trim();
            mission.RequiredAmount = requiredAmount;

            if (!string.IsNullOrWhiteSpace(rewardId) && rewardAmount > 0d)
            {
                mission.Rewards.Add(new MissionRewardEntry
                {
                    ResourceId = rewardId.Trim(),
                    Amount = rewardAmount
                });
            }

            AssetDatabase.CreateAsset(mission, path);
            EditorUtility.SetDirty(mission);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(mission, context.Settings);
            context.Notify("Mission created.", MessageType.Success);
        }

        private void Browse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Missions", EditorStyles.boldLabel);
            search = EditorGUILayout.TextField("Search", search);

            scroll = EditorGUILayout.BeginScrollView(
                scroll,
                GUILayout.MinHeight(220),
                GUILayout.MaxHeight(390));

            foreach (string guid in AssetDatabase.FindAssets("t:MissionDefinition"))
            {
                MissionDefinition mission = AssetDatabase.LoadAssetAtPath<MissionDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (mission == null)
                {
                    continue;
                }

                string haystack = $"{mission.DisplayName} {mission.MissionId}";
                if (!string.IsNullOrWhiteSpace(search) &&
                    haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField(
                    $"{mission.DisplayName} [{mission.MissionId}] " +
                    $"{mission.MissionType}/{mission.ObjectiveType}");

                if (GUILayout.Button("Open", GUILayout.Width(48)))
                {
                    Selection.activeObject = mission;
                }

                if (GUILayout.Button("Duplicate", GUILayout.Width(70)))
                {
                    Duplicate(context, mission);
                }

                if (GUILayout.Button("Delete", GUILayout.Width(52)))
                {
                    Delete(context, mission);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private static void Duplicate(ContentStudioContext context, MissionDefinition source)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string sourceDirectory = System.IO.Path.GetDirectoryName(sourcePath) ?? "Assets";
            string destinationPath = AssetDatabase.GenerateUniqueAssetPath(
                System.IO.Path.Combine(sourceDirectory, source.name + "Copy.asset").Replace('\\', '/'));

            if (!AssetDatabase.CopyAsset(sourcePath, destinationPath))
            {
                context.Notify("Could not duplicate mission.", MessageType.Error);
                return;
            }

            MissionDefinition copy = AssetDatabase.LoadAssetAtPath<MissionDefinition>(destinationPath);
            if (copy == null)
            {
                context.Notify("Mission copy could not be loaded.", MessageType.Error);
                return;
            }

            copy.DisplayName = source.DisplayName + " Copy";
            copy.MissionId = CreateUniqueId(copy.DisplayName);
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();

            ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
            context.Notify("Mission duplicated.", MessageType.Success);
        }

        private static void Delete(ContentStudioContext context, MissionDefinition mission)
        {
            if (context.Settings.ConfirmDestructiveActions &&
                !EditorUtility.DisplayDialog(
                    "Delete Mission",
                    $"Delete '{mission.DisplayName}'?",
                    "Delete",
                    "Cancel"))
            {
                return;
            }

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(mission));
            AssetDatabase.SaveAssets();
            context.Notify("Mission deleted.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static string CreateUniqueId(string displayName)
        {
            string id = ContentStudioAssetUtility.ToStableId("mission", displayName);
            int suffix = 2;

            while (FindById(id) != null)
            {
                id = ContentStudioAssetUtility.ToStableId(
                    "mission",
                    displayName + " " + suffix++);
            }

            return id;
        }

        private static MissionDefinition FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:MissionDefinition"))
            {
                MissionDefinition mission = AssetDatabase.LoadAssetAtPath<MissionDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (mission != null &&
                    string.Equals(mission.MissionId, id, StringComparison.OrdinalIgnoreCase))
                {
                    return mission;
                }
            }

            return null;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, MissionDefinition> ids =
                new Dictionary<string, MissionDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (string guid in AssetDatabase.FindAssets("t:MissionDefinition"))
            {
                MissionDefinition mission = AssetDatabase.LoadAssetAtPath<MissionDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));

                if (mission == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(mission.MissionId))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"'{mission.name}' has no MissionId.",
                        mission);
                }
                else if (ids.TryGetValue(mission.MissionId, out MissionDefinition duplicate))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"Duplicate MissionId '{mission.MissionId}' in '{duplicate.name}' and '{mission.name}'.",
                        mission);
                }
                else
                {
                    ids.Add(mission.MissionId, mission);
                }

                if (mission.RequiredAmount <= 0d)
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Error,
                        DisplayName,
                        $"'{mission.DisplayName}' has invalid RequiredAmount.",
                        mission);
                }

                if (mission.HeroReward == null && (mission.Rewards == null || mission.Rewards.Count == 0))
                {
                    yield return new ContentStudioValidationIssue(
                        ContentStudioValidationSeverity.Warning,
                        DisplayName,
                        $"'{mission.DisplayName}' has no rewards.",
                        mission);
                    continue;
                }

                foreach (MissionRewardEntry reward in mission.Rewards)
                {
                    if (reward == null ||
                        string.IsNullOrWhiteSpace(reward.ResourceId) ||
                        reward.Amount <= 0d)
                    {
                        yield return new ContentStudioValidationIssue(
                            ContentStudioValidationSeverity.Warning,
                            DisplayName,
                            $"'{mission.DisplayName}' contains an invalid reward.",
                            mission);
                    }
                }
            }
        }
    }
}
#endif
