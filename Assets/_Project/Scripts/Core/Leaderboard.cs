using System;
using System.Collections.Generic;
using UnityEngine;

namespace TopDownRPG.Core
{
    [Serializable]
    public class RunRecord
    {
        public float time;
        public int deaths;
        public string date;
    }

    [Serializable]
    public class LeaderboardData
    {
        public List<RunRecord> records = new List<RunRecord>();
    }

    /// Local top-10 victories, sorted by clear time, persisted as JSON in
    /// PlayerPrefs. Only real victories are recorded (abandons never call in).
    public static class Leaderboard
    {
        private const string Key = "Leaderboard";
        private const int MaxRecords = 10;

        public static List<RunRecord> Records => Load().records;

        /// Stores the run and returns its 1-based rank (MaxRecords + 1 if it fell off).
        public static int Record(float time, int deaths)
        {
            var data = Load();
            var record = new RunRecord
            {
                time = time,
                deaths = deaths,
                date = DateTime.Now.ToString("yyyy-MM-dd"),
            };
            data.records.Add(record);
            data.records.Sort((a, b) => a.time.CompareTo(b.time));
            if (data.records.Count > MaxRecords)
                data.records.RemoveRange(MaxRecords, data.records.Count - MaxRecords);

            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();

            int rank = data.records.IndexOf(record) + 1;
            return rank > 0 ? rank : MaxRecords + 1;
        }

        private static LeaderboardData Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new LeaderboardData();
            return JsonUtility.FromJson<LeaderboardData>(json) ?? new LeaderboardData();
        }
    }
}
