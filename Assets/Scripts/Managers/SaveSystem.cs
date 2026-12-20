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
        public int gems = 0;
        public int highestUnlockedLevel = 1;
        public int claimedStarChestCount = 0;
        public bool dailyBonusClaimed = false;
        public bool starterCrateClaimed = false;
        public int dailyRewardDay = 0;
        public int[] upgradeLevels = new int[4];
        public int[] levelStars = new int[5];
        public int[] levelBestScores = new int[5];
        public float masterVolume = 0.85f;
        public float musicVolume = 0.70f;
        public float sfxVolume = 0.85f;
        public bool musicEnabled = true;
        public bool sfxEnabled = true;
        public bool vibrationEnabled = true;
    }

    public static class SaveSystem
    {
        private const int DefaultUpgradeCount = 4;
        private const int DefaultLevelCount = 5;

        private static SaveData _cached;
        private static int _minUpgradeCount = DefaultUpgradeCount;
        private static int _minLevelCount = DefaultLevelCount;
        private const string WebSaveKey = "ecoswarm_save_json";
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
#if UNITY_WEBGL && !UNITY_EDITOR
                // Browser builds: PlayerPrefs is stored in IndexedDB and survives page reloads reliably
                string webJson = PlayerPrefs.GetString(WebSaveKey, string.Empty);
                if (!string.IsNullOrEmpty(webJson))
                {
                    _cached = JsonUtility.FromJson<SaveData>(webJson);
                }
#else
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _cached = JsonUtility.FromJson<SaveData>(json);
                }
#endif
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
            _cached.highestUnlockedLevel = Mathf.Clamp(_cached.highestUnlockedLevel, 1, Mathf.Max(DefaultLevelCount, GameSession.TotalLevels));
            return _cached;
        }

        public static void EnsureLevelCapacity(int levelCount)
        {
            _minLevelCount = Mathf.Max(_minLevelCount, levelCount);
            if (_cached != null) EnsureArrayLengths(_cached);
        }

        public static void EnsureUpgradeCapacity(int upgradeCount)
        {
            _minUpgradeCount = Mathf.Max(_minUpgradeCount, upgradeCount);
            if (_cached != null) EnsureArrayLengths(_cached);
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
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebSaveKey, json);
                PlayerPrefs.Save();
#else
                File.WriteAllText(SavePath, json);
#endif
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

        public static int GetTotalStars()
        {
            int sum = 0;
            int[] stars = Data.levelStars;
            for (int i = 0; i < stars.Length; i++)
            {
                sum += stars[i];
            }
            return sum;
        }

        public const int MaxStarChestCount = 5;

        public static int GetNextStarChestThreshold()
        {
            if (Data.claimedStarChestCount >= MaxStarChestCount) return -1;
            return (Data.claimedStarChestCount + 1) * 3;
        }

        public static int GetNextStarChestReward()
        {
            return 75 + Data.claimedStarChestCount * 55;
        }

        public static bool CanClaimStarChest()
        {
            int threshold = GetNextStarChestThreshold();
            return threshold > 0 && GetTotalStars() >= threshold;
        }

        public static int TryClaimStarChest()
        {
            if (!CanClaimStarChest()) return 0;
            int reward = GetNextStarChestReward();
            Data.totalEnergy += reward;
            Data.claimedStarChestCount++;
            Save();
            return reward;
        }

        public static bool CanClaimDailyReward()
        {
            return !Data.dailyBonusClaimed;
        }

        public static (int coins, int gems, string desc) GetDailyRewardSpec(int dayIndex)
        {
            return dayIndex switch
            {
                0 => (200, 0, "+200"),
                1 => (0, 10, "+10"),
                2 => (120, 3, "+1 LEAF"),
                3 => (140, 3, "+1 ROCK"),
                4 => (160, 4, "+1 WATER"),
                5 => (180, 5, "+1 VINE"),
                _ => (500, 25, "+500\n+25")
            };
        }

        public static (int coins, int gems) ClaimDailyReward()
        {
            int dayIdx = Mathf.Clamp(Data.dailyRewardDay, 0, 6);
            var spec = GetDailyRewardSpec(dayIdx);
            Data.totalEnergy += spec.coins;
            Data.gems += spec.gems;
            Data.dailyBonusClaimed = true;
            Data.dailyRewardDay = (dayIdx + 1) % 7;
            Save();
            return (spec.coins, spec.gems);
        }

        private static void EnsureArrayLengths(SaveData data)
        {
            int targetUpgrades = Mathf.Max(_minUpgradeCount, data.upgradeLevels != null ? data.upgradeLevels.Length : 0);
            if (data.upgradeLevels == null || data.upgradeLevels.Length < targetUpgrades)
            {
                var resized = new int[targetUpgrades];
                if (data.upgradeLevels != null)
                {
                    Array.Copy(data.upgradeLevels, resized, data.upgradeLevels.Length);
                }
                data.upgradeLevels = resized;
            }

            int targetLevels = Mathf.Max(_minLevelCount, data.levelStars != null ? data.levelStars.Length : 0);
            if (data.levelStars == null || data.levelStars.Length < targetLevels)
            {
                var resized = new int[targetLevels];
                if (data.levelStars != null)
                {
                    Array.Copy(data.levelStars, resized, data.levelStars.Length);
                }
                data.levelStars = resized;
            }

            if (data.levelBestScores == null || data.levelBestScores.Length < targetLevels)
            {
                var resized = new int[targetLevels];
                if (data.levelBestScores != null)
                {
                    Array.Copy(data.levelBestScores, resized, data.levelBestScores.Length);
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
        public static int TotalLevels = 5;
        public static bool OpenShopOnMenuLoad = false;
        public static bool SkipSplashOnMenuLoad = false;
    }
}
