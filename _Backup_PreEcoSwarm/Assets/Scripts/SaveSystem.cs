using System;
using System.IO;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Persistent player progression, economy, level unlocks, stars, and audio settings.
    /// Saved to JSON immediately on purchases, level results, and setting updates.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int totalEnergy = 0;
        public int highestUnlockedLevel = 1;
        public int[] upgradeLevels = new int[4];
        public int[] levelStars = new int[5];
        public int[] levelBestScores = new int[5];
        public float masterVolume = 0.85f;
        public float musicVolume = 0.70f;
        public float sfxVolume = 0.85f;
    }

    public static class SaveSystem
    {
        private const int UpgradeCount = 4;
        private const int LevelCount = 5;

        private static SaveData _cached;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "ecoswarm_save.json");

        public static SaveData Data
        {
            get
            {
                if (_cached == null)
                {
                    Load();
                }
                return _cached;
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _cached = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SaveSystem Load failed, using defaults: {ex.Message}");
            }

            if (_cached == null)
            {
                _cached = new SaveData();
            }

            EnsureArrayLengths(_cached);
            _cached.highestUnlockedLevel = Mathf.Clamp(_cached.highestUnlockedLevel, 1, LevelCount);
            return _cached;
        }

        public static void Save()
        {
            if (_cached == null)
            {
                return;
            }

            EnsureArrayLengths(_cached);
            try
            {
                string json = JsonUtility.ToJson(_cached, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SaveSystem Save failed: {ex.Message}");
            }
        }

        public static void ResetAll()
        {
            _cached = new SaveData();
            Save();
        }

        public static int GetTotalUpgradeLevel()
        {
            int sum = 0;
            int[] levels = Data.upgradeLevels;
            for (int i = 0; i < levels.Length; i++)
            {
                sum += levels[i];
            }
            return sum;
        }

        private static void EnsureArrayLengths(SaveData data)
        {
            if (data.upgradeLevels == null || data.upgradeLevels.Length != UpgradeCount)
            {
                var resized = new int[UpgradeCount];
                if (data.upgradeLevels != null)
                {
                    Array.Copy(data.upgradeLevels, resized, Mathf.Min(data.upgradeLevels.Length, UpgradeCount));
                }
                data.upgradeLevels = resized;
            }

            if (data.levelStars == null || data.levelStars.Length != LevelCount)
            {
                var resized = new int[LevelCount];
                if (data.levelStars != null)
                {
                    Array.Copy(data.levelStars, resized, Mathf.Min(data.levelStars.Length, LevelCount));
                }
                data.levelStars = resized;
            }

            if (data.levelBestScores == null || data.levelBestScores.Length != LevelCount)
            {
                var resized = new int[LevelCount];
                if (data.levelBestScores != null)
                {
                    Array.Copy(data.levelBestScores, resized, Mathf.Min(data.levelBestScores.Length, LevelCount));
                }
                data.levelBestScores = resized;
            }
        }
    }

    /// <summary>
    /// Lightweight cross-scene navigation state (avoids DontDestroyOnLoad singletons fighting scene reloads).
    /// </summary>
    public static class GameSession
    {
        public static int SelectedLevelIndex = 1;
        public static bool OpenShopOnMenuLoad = false;
        public static bool SkipSplashOnMenuLoad = false;
    }
}
