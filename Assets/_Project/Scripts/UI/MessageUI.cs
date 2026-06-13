using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Center-screen transient messages ("Chamber cleared", "You got the Boss Key!").
    [RequireComponent(typeof(Text))]
    public class MessageUI : MonoBehaviour
    {
        [SerializeField] private float defaultDuration = 3f;

        private Text label;
        private float hideAt;

        private void Awake()
        {
            label = GetComponent<Text>();
            label.enabled = false;
        }

        private void OnEnable()
        {
            GameEvents.MessageShown += Show;
            GameEvents.BossDefeated += ShowVictory;
        }

        private void OnDisable()
        {
            GameEvents.MessageShown -= Show;
            GameEvents.BossDefeated -= ShowVictory;
        }

        private void Update()
        {
            if (label.enabled && Time.time >= hideAt) label.enabled = false;
        }

        private void Show(string message)
        {
            label.enabled = true;
            label.text = message;
            hideAt = Time.time + defaultDuration;
        }

        private void ShowVictory()
        {
            int seconds = (int)RunStats.Elapsed;
            string rank = RunStats.LastRank >= 1 && RunStats.LastRank <= 10
                ? $"  •  Rank #{RunStats.LastRank}" : "";
            string star = RunStats.LastRunWasBest ? "   ★ NEW BEST" : "";
            Show($"DUNGEON CLEARED!   {seconds / 60:00}:{seconds % 60:00}  •  {RunStats.Deaths} lives lost{rank}{star}");
            hideAt = Time.time + 60f; // stays up until the dungeon restarts
        }
    }
}
