using System.IO;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Managers
{
    /// <summary>
    /// Central manager responsible for saving and loading player progress.
    ///
    /// Local JSON storage with automatic recovery from the previous valid save.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public static bool IsApplicationQuitting { get; private set; }

        private const string SaveFileName = "save_data.json";

        public SaveData CurrentSave { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private SaveFileStore store;
        private bool writesBlocked;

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
                transform.SetParent(null);

            DontDestroyOnLoad(gameObject);

            store = new SaveFileStore(SavePath);
            LoadOrCreateSave();

            Debug.Log("[SaveManager] SaveManager ready.");
        }

        /// <summary>
        /// Loads the save file if it exists. Otherwise, creates a new save.
        /// </summary>
        public void LoadOrCreateSave()
        {
            Load();
        }

        /// <summary>
        /// Creates a new default save data object.
        /// </summary>
        public void CreateNewSave()
        {
            CurrentSave = new SaveData
            {
                FirstRunTutorialPending = true,
                ForestChapter = Progression.ForestChapter.ChooseStarter
            };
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
                CreateNewSave();
            }

            return TrySaveSnapshot(CurrentSave, logSuccess);
        }

        internal bool TrySaveSnapshot(SaveData snapshot, bool logSuccess = true)
        {
            if (writesBlocked) return false;

            try
            {
                store.Write(snapshot);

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
            try
            {
                var loaded = store.Load();
                writesBlocked = false;
                if (loaded != null)
                {
                    Progression.ForestStory.RestoreGuardian(loaded);
                    CurrentSave = loaded;
                    Debug.Log("[SaveManager] Save loaded.");
                    return;
                }
            }
            catch (System.Exception error)
            {
                writesBlocked = true;
                Debug.LogError($"[SaveManager] No se pudo leer la partida. Guardado suspendido: {error.Message}");
                if (CurrentSave == null) CreateNewSave();
                return;
            }

            CreateNewSave();
            Save();
        }

        /// <summary>
        /// Deletes the local save file and creates a new default save.
        /// </summary>
        public void DeleteSave()
        {
            store.Delete();
            writesBlocked = false;
            CreateNewSave();
            Save();

            Debug.Log("[SaveManager] Save deleted and recreated.");
        }

#if UNITY_EDITOR
        [ContextMenu("Probar recuperación de respaldo")]
        private void TestBackupRecovery()
        {
            if (!Application.isPlaying) return;

            string path = Path.Combine(Application.temporaryCachePath, Path.GetRandomFileName());
            var test = new SaveFileStore(path);
            try
            {
                test.Write(new SaveData { Gold = 123 });
                test.Write(new SaveData { Gold = 456 });
                string expected = File.ReadAllText(path + ".bak");
                File.WriteAllText(path, "{");
                var recovered = new SaveFileStore(path).Load();
                bool repaired = File.ReadAllText(path) == expected && File.ReadAllText(path + ".bak") == expected;
                var restored = new SaveFileStore(path).Load();
                if (repaired && recovered?.Gold == 123 && restored?.Gold == 123)
                    Debug.Log("[SaveManager] Prueba de respaldo correcta. Se recuperaron 123 de oro y se restauró el archivo principal.");
                else
                    Debug.LogError("[SaveManager] Falló la prueba de respaldo.");
            }
            finally
            {
                test.Delete();
            }
        }
#endif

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
