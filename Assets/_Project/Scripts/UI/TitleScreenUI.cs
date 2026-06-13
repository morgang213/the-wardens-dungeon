using System.Collections;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Full-screen overlay shown at the start of a run (not after death reloads).
    /// Freezes time until the player presses a start input. Wired by the bootstrap.
    public class TitleScreenUI : MonoBehaviour
    {
        public CanvasGroup group;
        public Text prompt;
        public Text bestLabel;

        private bool active;

        private void Awake()
        {
            if (RunStats.RunActive)
            {
                // mid-run death reload: skip straight back into the dungeon
                Time.timeScale = 1f;
                Hide();
                return;
            }

            active = true;
            Time.timeScale = 0f;
            if (bestLabel != null)
            {
                var records = Leaderboard.Records;
                if (records.Count == 0)
                {
                    bestLabel.text = "";
                }
                else
                {
                    var sb = new System.Text.StringBuilder("—  FASTEST CLEARS  —\n");
                    for (int i = 0; i < records.Count && i < 5; i++)
                    {
                        int t = (int)records[i].time;
                        sb.AppendLine($"#{i + 1}    {t / 60:00}:{t % 60:00}    •    {records[i].deaths} lives lost");
                    }
                    bestLabel.text = sb.ToString();
                }
            }
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = true;
                StartCoroutine(FadeGroup(0f, 1f, 0.3f));
            }
        }

        private void Update()
        {
            if (!active) return;

            if (prompt != null)
            {
                var color = prompt.color;
                color.a = 0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 1.1f, 1f);
                prompt.color = color;
            }

            bool pressed =
                (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame ||
                                             Gamepad.current.buttonSouth.wasPressedThisFrame));
            if (!pressed) return;

            Time.timeScale = 1f;
            RunStats.StartRun();
            Sfx.Play(SfxId.Key);
            active = false;
            if (group != null)
            {
                group.blocksRaycasts = false;
                StartCoroutine(FadeGroup(1f, 0f, 0.35f));
            }
        }

        private IEnumerator FadeGroup(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        private void Hide()
        {
            active = false;
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
            }
        }
    }
}
