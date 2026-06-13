using UnityEngine;

namespace TopDownRPG.Core
{
    /// Run-wide stats that survive scene reloads (deaths restart the scene, not the
    /// run). Statics reset when play mode starts; a victory ends the run so the next
    /// load shows the title screen again.
    public static class RunStats
    {
        public static bool RunActive { get; private set; }
        public static int Deaths { get; private set; }
        public static bool LastRunWasBest { get; private set; }
        public static int LastRank { get; private set; }
        public static float Elapsed => RunActive ? Time.time - startTime : 0f;

        /// Best clear time across sessions; -1 when no run has been completed yet.
        public static float BestClearTime => PlayerPrefs.GetFloat("BestClearTime", -1f);

        private static float startTime;

        public static void StartRun()
        {
            if (RunActive) return;
            RunActive = true;
            Deaths = 0;
            LastRunWasBest = false;
            LastRank = 0;
            startTime = Time.time;
        }

        public static void RecordVictory()
        {
            float best = PlayerPrefs.GetFloat("BestClearTime", float.MaxValue);
            LastRunWasBest = Elapsed < best;
            if (LastRunWasBest)
            {
                PlayerPrefs.SetFloat("BestClearTime", Elapsed);
                PlayerPrefs.Save();
            }
            LastRank = Leaderboard.Record(Elapsed, Deaths);
        }

        public static void NotifyDeath() => Deaths++;

        public static void EndRun() => RunActive = false;
    }
}
