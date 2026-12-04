using System;
using System.IO;
using ProjectNexus.Core;
using UnityEngine;

namespace ProjectNexus.Save
{
    [Serializable]
    public sealed class ProfileData
    {
        public int version = 1;
        public GameSettings settings = new GameSettings();
        public int bestScore;
        public int bestWave;
        public bool bestRunWasVictory;
    }

    /// <summary>Local JSON profile: settings and best score only.</summary>
    public static class ProfileStore
    {
        private const string FileName = "profile.json";
        private static string _pathOverride;

        public static string FilePath => _pathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Redirects the profile, so tests and automated runs never touch the player's file.</summary>
        public static void OverridePath(string path) => _pathOverride = path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _pathOverride = null;

        public static ProfileData Load()
        {
            ProfileData data = null;
            try
            {
                if (File.Exists(FilePath))
                    data = JsonUtility.FromJson<ProfileData>(File.ReadAllText(FilePath));
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException ||
                                              exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Profile could not be read, using defaults: {exception.Message}");
            }

            data ??= new ProfileData();
            data.settings ??= new GameSettings();
            data.settings.Sanitize();
            data.bestScore = Math.Max(0, data.bestScore);
            data.bestWave = Math.Max(0, data.bestWave);
            return data;
        }

        public static bool Save(ProfileData data)
        {
            try
            {
                var temporary = FilePath + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? ".");
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
                File.Move(temporary, FilePath);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Profile could not be saved: {exception.Message}");
                return false;
            }
        }

        public static void SaveSettings(GameSettings settings)
        {
            var data = Load();
            data.settings = settings.Sanitize();
            Save(data);
        }

        /// <summary>Stores the run if it beats the best score. Returns true on a new record.</summary>
        public static bool SubmitRun(int score, int wave, bool victory)
        {
            var data = Load();
            var record = score > data.bestScore;
            if (record)
            {
                data.bestScore = score;
                data.bestRunWasVictory = victory;
            }

            data.bestWave = Math.Max(data.bestWave, wave);
            Save(data);
            return record;
        }
    }
}
