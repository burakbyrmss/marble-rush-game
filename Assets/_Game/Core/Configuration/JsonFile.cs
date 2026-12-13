using System;
using System.IO;
using UnityEngine;

namespace MarbleRush.Core.Configuration
{
    /// <summary>
    /// Loads and saves small local JSON files (settings, Leaderboard). A failure is logged and never stops the game:
    /// a stream must keep running even if the disk misbehaves.
    /// </summary>
    public static class JsonFile
    {
        /// <summary>
        /// Reads <paramref name="path"/>. Returns false when it does not exist or cannot be read. A file that cannot be
        /// parsed is renamed to <c>.bad</c>, so the next save does not destroy something the streamer may want back.
        /// </summary>
        public static bool TryLoad<T>(string path, out T value) where T : class
        {
            value = null;
            if (!File.Exists(path))
                return false;

            try
            {
                value = JsonUtility.FromJson<T>(File.ReadAllText(path));
                if (value != null)
                    return true;
                throw new FormatException("Empty JSON.");
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException)
            {
                Debug.LogWarning($"[JsonFile] {path} is not valid JSON ({e.Message}); keeping it as .bad and starting fresh.");
                TryMove(path, path + ".bad");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[JsonFile] Could not read {path}: {e.Message}");
            }
            return false;
        }

        /// <summary>Writes to a temporary file first, then swaps it in, so a crash mid-write never leaves half a file.</summary>
        public static void Save<T>(string path, T value)
        {
            string temporary = path + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(temporary, JsonUtility.ToJson(value, prettyPrint: true));
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[JsonFile] Could not save {path}: {e.Message}");
            }
        }

        static void TryMove(string from, string to)
        {
            try
            {
                if (File.Exists(to))
                    File.Delete(to);
                File.Move(from, to);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[JsonFile] Could not move {from}: {e.Message}");
            }
        }
    }
}
