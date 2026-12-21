using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Persistent local storage (PlayerPrefs). All keys share a prefix so tests can use an isolated namespace.
    /// </summary>
    public static class SaveManager
    {
        public const string DefaultPrefix = "cc_";

        /// <summary>Tests switch this to keep their data away from the real save.</summary>
        public static string KeyPrefix = DefaultPrefix;

        static string K(string name) => KeyPrefix + name;

        public static float BestDistance
        {
            get => PlayerPrefs.GetFloat(K("best_distance"), 0f);
            private set => PlayerPrefs.SetFloat(K("best_distance"), value);
        }

        public static int TotalCoins
        {
            get => PlayerPrefs.GetInt(K("coins"), 0);
            private set => PlayerPrefs.SetInt(K("coins"), value);
        }

        public static int TotalRuns
        {
            get => PlayerPrefs.GetInt(K("runs"), 0);
            private set => PlayerPrefs.SetInt(K("runs"), value);
        }

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(K("vol_master"), 1f);
            set { PlayerPrefs.SetFloat(K("vol_master"), Mathf.Clamp01(value)); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(K("vol_sfx"), 0.9f);
            set { PlayerPrefs.SetFloat(K("vol_sfx"), Mathf.Clamp01(value)); }
        }

        /// <summary>Records a finished run. Returns true when the distance is a new personal best.</summary>
        public static bool RecordRun(float distance, int coinsEarned)
        {
            bool isRecord = distance > BestDistance + 0.0001f;
            if (isRecord) BestDistance = distance;
            TotalCoins = TotalCoins + Mathf.Max(0, coinsEarned);
            TotalRuns = TotalRuns + 1;
            PlayerPrefs.Save();
            return isRecord;
        }

        public static void Save() => PlayerPrefs.Save();

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(K("best_distance"));
            PlayerPrefs.DeleteKey(K("coins"));
            PlayerPrefs.DeleteKey(K("runs"));
            PlayerPrefs.Save();
        }

        public static void DeleteAll()
        {
            ResetProgress();
            PlayerPrefs.DeleteKey(K("vol_master"));
            PlayerPrefs.DeleteKey(K("vol_sfx"));
            PlayerPrefs.Save();
        }
    }
}
