using System.IO;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Central manager responsible for saving and loading player progress.
    ///
    /// The MVP implementation uses local JSON storage.
    /// Future versions may support cloud save, encryption, migration and backup files.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private const string SaveFileName = "save_data.json";

        public SaveData CurrentSave { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (transform.parent != null)
        {
            transform.SetParent(null);
        }

        DontDestroyOnLoad(gameObject);

        LoadOrCreateSave();

        Debug.Log("[SaveManager] SaveManager ready.");
    }

        /// <summary>
        /// Loads the save file if it exists. Otherwise, creates a new save.
        /// </summary>
        public void LoadOrCreateSave()
        {
            if (File.Exists(SavePath))
            {
                Load();
            }
            else
            {
                CreateNewSave();
                Save();
            }
        }

        /// <summary>
        /// Creates a new default save data object.
        /// </summary>
        public void CreateNewSave()
        {
            CurrentSave = new SaveData();
            CurrentSave.EnsureDefaults();
        }

        /// <summary>
        /// Saves the current player data to disk as JSON.
        /// </summary>
        public void Save()
        {
            if (CurrentSave == null)
            {
                Debug.LogWarning("[SaveManager] CurrentSave is null. Creating new save before saving.");
                CurrentSave = new SaveData();
            CurrentSave.EnsureDefaults();
            }

            string json = JsonUtility.ToJson(CurrentSave, true);
            File.WriteAllText(SavePath, json);

            Debug.Log($"[SaveManager] Save completed at: {SavePath}");
        }

        /// <summary>
        /// Loads player data from disk.
        /// </summary>
        public void Load()
        {
            if (!File.Exists(SavePath))
            {
                Debug.LogWarning("[SaveManager] Save file not found. Creating new save.");
                CreateNewSave();
                return;
            }

            string json = File.ReadAllText(SavePath);
            CurrentSave = JsonUtility.FromJson<SaveData>(json);

            if (CurrentSave == null)
            {
                Debug.LogWarning("[SaveManager] Save file could not be parsed. Creating new save.");
                CreateNewSave();
            }
            else
            {
                CurrentSave.EnsureDefaults();
            }

            Debug.Log("[SaveManager] Save loaded.");
        }

        /// <summary>
        /// Deletes the local save file and creates a new default save.
        /// </summary>
        public void DeleteSave()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }

            CreateNewSave();
            Save();

            Debug.Log("[SaveManager] Save deleted and recreated.");
        }

        private void OnApplicationQuit()
        {
            Save();
            Instance = null;
        }
    }
}