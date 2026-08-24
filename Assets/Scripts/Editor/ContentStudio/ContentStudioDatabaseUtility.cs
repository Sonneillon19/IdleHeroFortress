#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public static class ContentStudioDatabaseUtility
    {
        public static bool ContainsReference(UnityEngine.Object database, string serializedArrayName, UnityEngine.Object asset)
        {
            if (database == null || asset == null || string.IsNullOrWhiteSpace(serializedArrayName))
                return false;

            SerializedObject serialized = new(database);
            SerializedProperty list = serialized.FindProperty(serializedArrayName);
            if (list == null || !list.isArray)
                return false;

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == asset)
                    return true;
            }
            return false;
        }

        public static bool AddReference(UnityEngine.Object database, string serializedArrayName, UnityEngine.Object asset, string undoName)
        {
            if (database == null || asset == null)
                return false;

            SerializedObject serialized = new(database);
            SerializedProperty list = serialized.FindProperty(serializedArrayName);
            if (list == null || !list.isArray)
                return false;

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == asset)
                    return false;
            }

            Undo.RecordObject(database, undoName);
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            list.GetArrayElementAtIndex(index).objectReferenceValue = asset;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(database);
            return true;
        }

        public static bool RemoveReference(UnityEngine.Object database, string serializedArrayName, UnityEngine.Object asset, string undoName)
        {
            if (database == null || asset == null)
                return false;

            SerializedObject serialized = new(database);
            SerializedProperty list = serialized.FindProperty(serializedArrayName);
            if (list == null || !list.isArray)
                return false;

            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != asset)
                    continue;

                Undo.RecordObject(database, undoName);
                element.objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(i);
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(database);
                return true;
            }

            return false;
        }

        public static void RemoveNullEntries(UnityEngine.Object database, string serializedArrayName, string undoName)
        {
            if (database == null)
                return;

            SerializedObject serialized = new(database);
            SerializedProperty list = serialized.FindProperty(serializedArrayName);
            if (list == null || !list.isArray)
                return;

            bool changed = false;
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue != null)
                    continue;

                if (!changed)
                    Undo.RecordObject(database, undoName);
                list.DeleteArrayElementAtIndex(i);
                changed = true;
            }

            if (!changed)
                return;

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(database);
        }

        public static T DuplicateScriptableObject<T>(T source, string newIdProperty, string newId, string newDisplayProperty, string newDisplayName)
            where T : ScriptableObject
        {
            if (source == null)
                return null;

            string sourcePath = AssetDatabase.GetAssetPath(source);
            string directory = System.IO.Path.GetDirectoryName(sourcePath)?.Replace("\\", "/");
            string safeName = ContentStudioAssetUtility.SanitizeFileName(newDisplayName, source.name + "_Copy");
            string targetPath = AssetDatabase.GenerateUniqueAssetPath($"{directory}/{safeName}.asset");

            if (!AssetDatabase.CopyAsset(sourcePath, targetPath))
                return null;

            T copy = AssetDatabase.LoadAssetAtPath<T>(targetPath);
            if (copy == null)
                return null;

            SerializedObject serialized = new(copy);
            SerializedProperty id = serialized.FindProperty(newIdProperty);
            SerializedProperty display = serialized.FindProperty(newDisplayProperty);
            if (id != null)
                id.stringValue = newId;
            if (display != null)
                display.stringValue = newDisplayName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            copy.name = safeName;
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            return copy;
        }
    }
}
#endif
