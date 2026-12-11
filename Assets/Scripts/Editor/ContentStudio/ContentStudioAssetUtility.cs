#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public static class ContentStudioAssetUtility
    {
        public static Sprite DrawSpriteField(string label, Sprite sprite)
        {
            sprite = (Sprite)EditorGUILayout.ObjectField(label, sprite, typeof(Sprite), false);
            if (sprite == null)
                return null;

            Rect preview = EditorGUI.IndentedRect(EditorGUILayout.GetControlRect(false, 84f));
            preview.xMin += EditorGUIUtility.labelWidth;
            preview.width = Mathf.Clamp(preview.width, 1f, 144f);
            DrawSpritePreview(preview, sprite);
            return sprite;
        }

        private static void DrawSpritePreview(Rect preview, Sprite sprite)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            EditorGUI.DrawRect(preview, new Color(0.19f, 0.22f, 0.25f));
            if (sprite.packed)
            {
                Texture thumbnail = AssetPreview.GetAssetPreview(sprite) ?? AssetPreview.GetMiniThumbnail(sprite);
                if (thumbnail != null)
                    GUI.DrawTexture(preview, thumbnail, ScaleMode.ScaleToFit, true);
                if (AssetPreview.IsLoadingAssetPreview(sprite.GetInstanceID()))
                    EditorWindow.focusedWindow?.Repaint();
                return;
            }

            Texture2D texture = sprite.texture;
            if (texture == null)
                return;

            Rect source = sprite.rect;
            float scale = Mathf.Min(preview.width / source.width, preview.height / source.height);
            Vector2 size = source.size * scale;
            Rect image = new(preview.center - size * 0.5f, size);
            Rect uv = new(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(image, texture, uv, true);
        }

        public static string SanitizeFileName(string value, string fallback = "NewContent")
        {
            if (string.IsNullOrWhiteSpace(value))
                return fallback;

            StringBuilder builder = new();
            foreach (char c in value.Trim())
            {
                if (Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0)
                    continue;

                if (char.IsLetterOrDigit(c) || c == '_' || c == '-')
                    builder.Append(c);
                else if (char.IsWhiteSpace(c))
                    builder.Append('_');
            }

            return builder.Length > 0 ? builder.ToString() : fallback;
        }

        public static string ToStableId(string prefix, string displayName)
        {
            string baseName = SanitizeFileName(displayName, "content")
                .ToLowerInvariant()
                .Replace('-', '_');
            return string.IsNullOrWhiteSpace(prefix) ? baseName : $"{prefix}_{baseName}";
        }

        public static void EnsureFolder(string folderPath)
        {
            folderPath = Normalize(folderPath);
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string parent = Normalize(Path.GetDirectoryName(folderPath));
            string name = Path.GetFileName(folderPath);

            if (!string.IsNullOrWhiteSpace(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }

        public static string CreateContentFolder(string root, string itemName, bool createSupportFolders)
        {
            root = Normalize(root);
            EnsureFolder(root);

            string itemFolder = $"{root}/{SanitizeFileName(itemName)}";
            EnsureFolder(itemFolder);
            EnsureFolder($"{itemFolder}/Definitions");
            EnsureFolder($"{itemFolder}/Prefabs");

            if (createSupportFolders)
            {
                EnsureFolder($"{itemFolder}/Sprites");
                EnsureFolder($"{itemFolder}/Icons");
                EnsureFolder($"{itemFolder}/Animations");
                EnsureFolder($"{itemFolder}/Materials");
                EnsureFolder($"{itemFolder}/Audio");
            }

            return itemFolder;
        }

        public static GameObject CreateOrCopyPrefab(GameObject template, string prefabPath, string objectName)
        {
            prefabPath = Normalize(prefabPath);
            if (File.Exists(prefabPath))
                throw new InvalidOperationException($"Prefab already exists at '{prefabPath}'.");

            if (template != null)
            {
                string templatePath = AssetDatabase.GetAssetPath(template);
                if (!string.IsNullOrWhiteSpace(templatePath) && AssetDatabase.CopyAsset(templatePath, prefabPath))
                {
                    GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
                    try
                    {
                        prefabContents.name = objectName;
                        PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabContents);
                    }

                    return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                }
            }

            GameObject temp = new(objectName);
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        public static void PingAndSelect(UnityEngine.Object asset, ContentStudioSettings settings)
        {
            if (asset == null || settings == null)
                return;

            if (settings.AutoSelectCreatedAsset)
                Selection.activeObject = asset;

            if (settings.AutoPingCreatedAsset)
                EditorGUIUtility.PingObject(asset);
        }

        public static string Normalize(string path)
        {
            return string.IsNullOrWhiteSpace(path) ? string.Empty : path.Replace("\\", "/").TrimEnd('/');
        }
    }
}
#endif
