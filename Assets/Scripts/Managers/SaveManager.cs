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

        public static bool IsApplicationQuitting { get; private set; }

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
        IsApplicationQuitting = false;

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
            CurrentSave = new SaveData { FirstRunTutorialPending = true };
            CurrentSave.EnsureDefaults();
        }

        /// <summary>
        /// Saves the current player data to disk as JSON.
        /// </summary>
        public void Save()
        {
            TrySave();
        }

        /// <summary>
        /// Attempts to save without throwing when Unity is already tearing down objects.
        /// </summary>
        public bool TrySave(bool logSuccess = true)
        {
            if (CurrentSave == null)
            {
                if (IsApplicationQuitting)
                    return false;

                Debug.LogWarning("[SaveManager] CurrentSave is null. Creating new save before saving.");
                CurrentSave = new SaveData();
            }

            return TrySaveSnapshot(CurrentSave, logSuccess);
        }

        internal bool TrySaveSnapshot(SaveData snapshot, bool logSuccess = true)
        {
            snapshot.EnsureDefaults();

            try
            {
                string json = JsonUtility.ToJson(snapshot, true);
                string temporaryPath = SavePath + ".tmp";
                File.WriteAllText(temporaryPath, json);
                if (File.Exists(SavePath))
                    File.Replace(temporaryPath, SavePath, null);
                else
                    File.Move(temporaryPath, SavePath);

                if (logSuccess)
                    Debug.Log($"[SaveManager] Save completed at: {SavePath}");

                return true;
            }
            catch (System.Exception exception)
            {
                if (!IsApplicationQuitting)
                    Debug.LogError($"[SaveManager] Save failed: {exception.Message}");

                return false;
            }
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
            IsApplicationQuitting = true;
            TrySave(logSuccess: true);
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            IsApplicationQuitting = true;
            Instance = null;
        }
    }
}
