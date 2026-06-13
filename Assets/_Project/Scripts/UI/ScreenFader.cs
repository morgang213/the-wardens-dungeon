using System.Collections;
using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.UI
{
    /// Full-screen black fade: fades to black while dying, fades back in after the
    /// mid-run reload. Wired by the editor bootstrap.
    public class ScreenFader : MonoBehaviour
    {
        public CanvasGroup group;

        private void Awake()
        {
            if (group == null) return;
            if (RunStats.RunActive)
            {
                // arriving from a death reload: open on black, reveal the dungeon
                group.alpha = 1f;
                StartCoroutine(Fade(1f, 0f, 0.5f));
            }
            else
            {
                group.alpha = 0f; // fresh run: the title screen owns the reveal
            }
        }

        private void OnEnable() => GameEvents.PlayerDied += OnPlayerDied;
        private void OnDisable() => GameEvents.PlayerDied -= OnPlayerDied;

        private void OnPlayerDied()
        {
            StopAllCoroutines();
            StartCoroutine(Fade(0f, 1f, 1.6f));
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
