#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public static class ContentStudioSettingsProvider
    {
        private const string SettingsFolder = "Assets/Editor/IdleHeroFortress";
        private const string SettingsPath = SettingsFolder + "/ContentStudioSettings.asset";

        public static ContentStudioSettings GetOrCreate()
        {
            ContentStudioSettings settings = AssetDatabase.LoadAssetAtPath<ContentStudioSettings>(SettingsPath);
            if (settings != null)
                return settings;

            EnsureFolder("Assets/Editor");
            EnsureFolder(SettingsFolder);

            settings = ScriptableObject.CreateInstance<ContentStudioSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return settings;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);

            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
