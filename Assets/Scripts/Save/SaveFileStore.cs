using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace IdleHeroFortress.Save
{
    internal sealed class SaveFileStore
    {
        private const string ChecksumField = ",\n    \"saveChecksum\": \"";
        private readonly string path;
        private string BackupPath => path + ".bak";
        private string TemporaryPath => path + ".tmp";
        private string lastValidPrimary;

        internal SaveFileStore(string path)
        {
            this.path = path;
        }

        internal SaveData Load()
        {
            lastValidPrimary = null;
            if (TryRead(path, out var save, out var json))
            {
                lastValidPrimary = json;
                return save;
            }

            if (TryRead(BackupPath, out save, out json))
            {
                Debug.LogWarning("[SaveManager] Partida recuperada desde save_data.json.bak.");
                try
                {
                    // Never rotate the damaged file into the backup during recovery.
                    ReplacePrimary(json, false);
                }
                catch (IOException error)
                {
                    Debug.LogError($"[SaveManager] No se pudo restaurar el archivo principal: {error.Message}");
                }
                catch (UnauthorizedAccessException error)
                {
                    Debug.LogError($"[SaveManager] No se pudo restaurar el archivo principal: {error.Message}");
                }
                return save;
            }

            PreserveInvalidFile(path);
            PreserveInvalidFile(BackupPath);
            return null;
        }

        internal void Write(SaveData snapshot)
        {
            snapshot.EnsureDefaults();
            string payload = JsonUtility.ToJson(snapshot, true);
            // Store the checksum inside the JSON so the data and its checksum move together.
            string json = payload.Substring(0, payload.Length - 1) + ChecksumField + Checksum(payload) + "\"\n}";
            bool rotate = lastValidPrimary != null && File.Exists(path) && File.ReadAllText(path) == lastValidPrimary;
            ReplacePrimary(json, rotate);
        }

        private void ReplacePrimary(string json, bool rotate)
        {
            File.WriteAllText(TemporaryPath, json);
            if (File.Exists(path))
                File.Replace(TemporaryPath, path, rotate ? BackupPath : null);
            else
                File.Move(TemporaryPath, path);

            lastValidPrimary = json;
            if (!File.Exists(BackupPath))
                File.Copy(path, BackupPath);
        }

        internal void Delete()
        {
            lastValidPrimary = null;
            File.Delete(TemporaryPath);
            File.Delete(BackupPath);
            File.Delete(path);
        }

        private static bool TryRead(string filename, out SaveData save, out string json)
        {
            save = null;
            json = null;
            if (!File.Exists(filename)) return false;

            json = File.ReadAllText(filename);
            string payload = json.Trim();
            int marker = payload.LastIndexOf(ChecksumField, StringComparison.Ordinal);
            if (marker >= 0)
            {
                string stored = payload.Substring(marker + ChecksumField.Length);
                payload = payload.Substring(0, marker) + "}";
                if (stored != Checksum(payload) + "\"\n}") return false;
            }
            else if (payload.Contains("\"saveChecksum\""))
            {
                return false;
            }

            // Older saves have no checksum. JsonUtility can also parse an empty object,
            // so require the original progression fields before applying defaults.
            if (!payload.StartsWith("{", StringComparison.Ordinal) || !payload.EndsWith("}", StringComparison.Ordinal) ||
                !payload.Contains("\"Gold\"") || !payload.Contains("\"CurrentStage\""))
                return false;

            try
            {
                save = JsonUtility.FromJson<SaveData>(payload);
                if (save == null || save.CurrentStage < 1 || save.Gold < 0 || save.Gems < 0)
                    return false;
                save.EnsureDefaults();
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static string Checksum(string payload)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }

        private static void PreserveInvalidFile(string filename)
        {
            if (!File.Exists(filename)) return;
            string preserved = filename + ".corrupt." + DateTime.UtcNow.Ticks;
            File.Move(filename, preserved);
            Debug.LogWarning($"[SaveManager] Archivo inválido conservado en {preserved}.");
        }
    }
}
