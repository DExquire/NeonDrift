using System;
using UnityEngine;

namespace NeonDrift.Core
{
    [Serializable]
    public class SaveData
    {
        public int Version = 1;
        public int UnlockedLevel;
        public int[] Stars = new int[0];
        public int[] BestScores = new int[0];
        public int Paint;

        public float MasterVolume = 0.8f;
        public float MusicVolume = 0.55f;
        public float SfxVolume = 0.8f;
        public bool Fullscreen = true;
        public int ResolutionWidth;
        public int ResolutionHeight;
        public int QualityLevel = -1;
        public bool VSync = true;
        public bool ScreenShake = true;
    }

    /// <summary>PlayerPrefs + JsonUtility persistence for progress and settings.</summary>
    public static class SaveSystem
    {
        const string Key = "neondrift_save_v1";

        public static SaveData Data { get; private set; }

        public static void Load(int levelCount)
        {
            string json = PlayerPrefs.GetString(Key, "");
            SaveData data = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("NeonDrift: corrupt save, resetting. " + e.Message); }
            }
            Data = data ?? new SaveData();
            Data.Stars = Resize(Data.Stars, levelCount);
            Data.BestScores = Resize(Data.BestScores, levelCount);
            Data.UnlockedLevel = Mathf.Clamp(Data.UnlockedLevel, 0, levelCount - 1);
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static int TotalStars
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Data.Stars.Length; i++) sum += Data.Stars[i];
                return sum;
            }
        }

        /// <summary>Stores a level result; returns true when it is a new best score.</summary>
        public static bool RecordResult(int level, int stars, int score, int levelCount)
        {
            bool best = score > Data.BestScores[level];
            Data.Stars[level] = Mathf.Max(Data.Stars[level], stars);
            Data.BestScores[level] = Mathf.Max(Data.BestScores[level], score);
            if (stars > 0) Data.UnlockedLevel = Mathf.Clamp(Mathf.Max(Data.UnlockedLevel, level + 1), 0, levelCount - 1);
            Save();
            return best;
        }

        static int[] Resize(int[] source, int length)
        {
            int[] result = new int[length];
            if (source != null)
                for (int i = 0; i < Mathf.Min(length, source.Length); i++) result[i] = source[i];
            return result;
        }
    }
}
