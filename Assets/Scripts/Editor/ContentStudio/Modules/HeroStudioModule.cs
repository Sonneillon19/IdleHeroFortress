#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using IdleHeroFortress.Characters;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio.Modules
{
    public sealed class HeroStudioModule : IContentStudioModule
    {
        private string heroName = "New Hero";
        private string heroId = "hero_new_hero";
        private HeroRole role;
        private HeroRarity rarity;
        private float attackCooldown = 1f;
        private float attackRange = 6f;
        private HeroSkillType skillType;
        private string skillName = string.Empty;
        private string skillDescription = string.Empty;
        private int skillPowerPerRank;
        private GameObject prefabTemplateOverride;
        private Sprite portrait;
        private Sprite combatSprite;
        private Vector2 browseScroll;
        private string search = string.Empty;

        public string Id => "heroes";
        public string DisplayName => "Heroes";
        public int SortOrder => 100;
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;

        public void OnSelected(ContentStudioContext context)
        {
            prefabTemplateOverride ??= context.Settings.HeroPrefabTemplate;
        }

        public void DrawGUI(ContentStudioContext context)
        {
            DrawCreate(context);
            GUILayout.Space(16f);
            DrawBrowse(context);
        }

        private void DrawCreate(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Create Hero", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Creates folder structure, HeroDefinition and a prefab copied from the configured template. Registers the definition in HeroDatabase when configured.", UnityEditor.MessageType.Info);

            heroName = EditorGUILayout.TextField("Hero Name", heroName);
            heroId = EditorGUILayout.TextField("Hero Id", heroId);
            role = (HeroRole)EditorGUILayout.EnumPopup("Role", role);
            rarity = (HeroRarity)EditorGUILayout.EnumPopup("Rarity", rarity);
            HeroRarityStats stats = HeroRarityTable.Get(rarity);
            EditorGUILayout.LabelField("Health / level", $"{stats.BaseHealth} / +{stats.HealthPerLevel}");
            EditorGUILayout.LabelField("Damage / level", $"{stats.BaseDamage} / +{stats.DamagePerLevel}");
            EditorGUILayout.LabelField("Upgrade cost", $"{stats.UpgradeCostPerLevel} gold × current level");
            attackCooldown = Mathf.Max(0.05f, EditorGUILayout.FloatField("Attack Cooldown", attackCooldown));
            attackRange = Mathf.Max(0f, EditorGUILayout.FloatField("Attack Range", attackRange));
            skillType = (HeroSkillType)EditorGUILayout.EnumPopup("Skill Type", skillType);
            skillName = EditorGUILayout.TextField("Skill Name", skillName);
            skillDescription = EditorGUILayout.TextField("Skill Description", skillDescription);
            EditorGUILayout.LabelField("Skill cooldown", $"{stats.SkillCooldown:0.##} s");
            EditorGUILayout.LabelField("Skill power / level", $"{stats.SkillPower} / +{stats.SkillPowerPerLevel}");
            skillPowerPerRank = Mathf.Max(0, EditorGUILayout.IntField("Skill Power per Rank", skillPowerPerRank));
            prefabTemplateOverride = (GameObject)EditorGUILayout.ObjectField("Prefab Template", prefabTemplateOverride, typeof(GameObject), false);
            portrait = ContentStudioAssetUtility.DrawSpriteField("Portrait", portrait);
            combatSprite = ContentStudioAssetUtility.DrawSpriteField("Combat Sprite", combatSprite);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Generate Id", GUILayout.Width(110f)))
                heroId = ContentStudioAssetUtility.ToStableId("hero", heroName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(heroName) || string.IsNullOrWhiteSpace(heroId)))
            {
                if (GUILayout.Button("Create Hero", GUILayout.Height(30f)))
                    CreateHero(context);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawBrowse(ContentStudioContext context)
        {
            EditorGUILayout.LabelField("Browse Heroes", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Register repairs a missing HeroDatabase reference. Duplicate creates an independent definition and prefab. Delete removes the database reference first, then deletes the definition asset only.", UnityEditor.MessageType.None);
            search = EditorGUILayout.TextField("Search", search);

            browseScroll = EditorGUILayout.BeginScrollView(browseScroll, GUILayout.MinHeight(220f), GUILayout.MaxHeight(400f));
            foreach (string guid in AssetDatabase.FindAssets("t:HeroDefinition"))
            {
                HeroDefinition hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (hero == null) continue;

                string haystack = $"{hero.HeroName} {hero.HeroId} {hero.Role} {hero.Rarity}";
                if (!string.IsNullOrWhiteSpace(search) && haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{hero.HeroName}  [{hero.HeroId}]  {hero.Role} / {hero.Rarity}", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Ping", GUILayout.Width(42f))) EditorGUIUtility.PingObject(hero);
                if (GUILayout.Button("Open", GUILayout.Width(44f))) Selection.activeObject = hero;
                if (hero.HeroPrefab != null && GUILayout.Button("Prefab", GUILayout.Width(50f))) AssetDatabase.OpenAsset(hero.HeroPrefab);
                if (GUILayout.Button("Register", GUILayout.Width(60f)))
                {
                    bool changed = ContentStudioDatabaseUtility.AddReference(context.Settings.HeroDatabase, "heroes", hero, "Register Hero");
                    context.Notify(changed ? "Hero registered." : "Hero already registered or HeroDatabase is missing.", changed ? MessageType.Success : MessageType.Info);
                }
                if (GUILayout.Button("Duplicate", GUILayout.Width(66f))) DuplicateHero(context, hero);
                if (GUILayout.Button("Delete", GUILayout.Width(48f))) DeleteHero(context, hero);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void CreateHero(ContentStudioContext context)
        {
            string normalizedId = heroId.Trim();
            if (FindHeroById(normalizedId) != null)
            {
                context.Notify($"Hero Id '{normalizedId}' already exists.", MessageType.Error);
                return;
            }

            try
            {
                string safeName = ContentStudioAssetUtility.SanitizeFileName(heroName, "NewHero");
                string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.HeroesRoot, safeName, context.Settings.CreateSupportFolders);
                string definitionPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");
                string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Prefabs/{safeName}.prefab");

                GameObject prefab = ContentStudioAssetUtility.CreateOrCopyPrefab(prefabTemplateOverride != null ? prefabTemplateOverride : context.Settings.HeroPrefabTemplate, prefabPath, safeName);
                HeroDefinition definition = ScriptableObject.CreateInstance<HeroDefinition>();
                definition.HeroId = normalizedId;
                definition.HeroName = heroName.Trim();
                definition.Role = role;
                definition.Rarity = rarity;
                definition.AttackCooldown = attackCooldown;
                definition.AttackRange = attackRange;
                definition.SkillType = skillType;
                definition.SkillName = skillName.Trim();
                definition.SkillDescription = skillDescription.Trim();
                definition.SkillPowerPerRank = skillPowerPerRank;
                definition.HeroPrefab = prefab;
                definition.Portrait = portrait;
                definition.CombatSprite = combatSprite;

                AssetDatabase.CreateAsset(definition, definitionPath);
                ContentStudioDatabaseUtility.AddReference(context.Settings.HeroDatabase, "heroes", definition, "Register Hero");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ContentStudioAssetUtility.PingAndSelect(definition, context.Settings);
                context.Notify($"Hero '{definition.HeroName}' created successfully.", MessageType.Success);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                context.Notify($"Could not create hero: {ex.Message}", MessageType.Error);
            }
        }

        private static void DuplicateHero(ContentStudioContext context, HeroDefinition source)
        {
            string newName = source.HeroName + " Copy";
            string newId = ContentStudioAssetUtility.ToStableId("hero", newName);
            int suffix = 2;
            while (FindHeroById(newId) != null)
                newId = ContentStudioAssetUtility.ToStableId("hero", newName + " " + suffix++);

            try
            {
                string safeName = ContentStudioAssetUtility.SanitizeFileName(newName, source.name + "_Copy");
                string folder = ContentStudioAssetUtility.CreateContentFolder(context.Settings.HeroesRoot, safeName, context.Settings.CreateSupportFolders);
                string definitionPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Definitions/{safeName}Definition.asset");
                string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Prefabs/{safeName}.prefab");

                GameObject prefab = ContentStudioAssetUtility.CreateOrCopyPrefab(source.HeroPrefab, prefabPath, safeName);
                HeroDefinition copy = UnityEngine.Object.Instantiate(source);
                copy.name = safeName + "Definition";
                copy.HeroId = newId;
                copy.HeroName = newName;
                copy.HeroPrefab = prefab;
                AssetDatabase.CreateAsset(copy, definitionPath);
                ContentStudioDatabaseUtility.AddReference(context.Settings.HeroDatabase, "heroes", copy, "Register Hero Copy");
                AssetDatabase.SaveAssets();
                ContentStudioAssetUtility.PingAndSelect(copy, context.Settings);
                context.Notify($"Hero '{copy.HeroName}' duplicated.", MessageType.Success);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                context.Notify($"Could not duplicate hero: {ex.Message}", MessageType.Error);
            }
        }

        private static void DeleteHero(ContentStudioContext context, HeroDefinition hero)
        {
            if (context.Settings.ConfirmDestructiveActions && !EditorUtility.DisplayDialog("Delete Hero Definition", $"Delete '{hero.HeroName}' definition? The prefab and support folder are intentionally preserved for safety.", "Delete Definition", "Cancel"))
                return;

            ContentStudioDatabaseUtility.RemoveReference(context.Settings.HeroDatabase, "heroes", hero, "Unregister Hero");
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(hero));
            AssetDatabase.SaveAssets();
            context.Notify("Hero definition deleted. Prefab/support files were preserved.", MessageType.Success);
            GUIUtility.ExitGUI();
        }

        private static HeroDefinition FindHeroById(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:HeroDefinition"))
            {
                HeroDefinition hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (hero != null && string.Equals(hero.HeroId, id, StringComparison.OrdinalIgnoreCase)) return hero;
            }
            return null;
        }

        public IEnumerable<ContentStudioValidationIssue> Validate(ContentStudioContext context)
        {
            Dictionary<string, HeroDefinition> ids = new(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in AssetDatabase.FindAssets("t:HeroDefinition"))
            {
                HeroDefinition hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (hero == null) continue;

                if (string.IsNullOrWhiteSpace(hero.HeroId))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{hero.name}' has no HeroId.", hero);
                else if (ids.TryGetValue(hero.HeroId, out HeroDefinition duplicate))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"Duplicate HeroId '{hero.HeroId}' in '{duplicate.name}' and '{hero.name}'.", hero);
                else ids.Add(hero.HeroId, hero);

                if (string.IsNullOrWhiteSpace(hero.HeroName))
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{hero.name}' has no HeroName.", hero);
                if (hero.HeroPrefab == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{hero.name}' has no HeroPrefab.", hero);
                else if (hero.HeroPrefab.GetComponent<HeroUnit>() == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"Prefab for '{hero.HeroName}' has no HeroUnit component.", hero.HeroPrefab);
                if (hero.Portrait == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{hero.HeroName}' has no portrait yet.", hero);
                if (hero.CombatSprite == null)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{hero.HeroName}' has no combat sprite yet.", hero);
                if (hero.Stats.BaseHealth <= 0)
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Error, DisplayName, $"'{hero.HeroName}' BaseHealth must be greater than zero.", hero);

                if (context.Settings.HeroDatabase != null && !ContentStudioDatabaseUtility.ContainsReference(context.Settings.HeroDatabase, "heroes", hero))
                {
                    HeroDefinition captured = hero;
                    yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, $"'{hero.HeroName}' is not registered in HeroDatabase.", hero,
                        () => ContentStudioDatabaseUtility.AddReference(context.Settings.HeroDatabase, "heroes", captured, "Register Missing Hero"), "Register");
                }
            }

            if (context.Settings.HeroDatabase != null)
            {
                SerializedObject serialized = new(context.Settings.HeroDatabase);
                SerializedProperty list = serialized.FindProperty("heroes");
                for (int i = 0; list != null && i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        yield return new ContentStudioValidationIssue(ContentStudioValidationSeverity.Warning, DisplayName, "HeroDatabase contains null entries.", context.Settings.HeroDatabase,
                            () => ContentStudioDatabaseUtility.RemoveNullEntries(context.Settings.HeroDatabase, "heroes", "Clean Hero Database"), "Clean");
                }
            }
        }
    }
}
#endif
