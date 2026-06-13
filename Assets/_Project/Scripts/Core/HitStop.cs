using System.Collections;
using UnityEngine;

namespace TopDownRPG.Core
{
    /// Brief near-freeze on impactful hits. Respects the title screen (timeScale 0)
    /// and yields to other timeScale owners (e.g. the boss death slow-mo) by only
    /// restoring if the scale is still its own dip value.
    public class HitStop : MonoBehaviour
    {
        private const float DipScale = 0.05f;

        private static HitStop instance;
        private Coroutine active;

        private void Awake() => instance = this;

        public static void Do(float duration = 0.045f)
        {
            if (instance != null) instance.Run(duration);
        }

        private void Run(float duration)
        {
            if (Time.timeScale <= 0f) return; // title screen owns the clock
            if (active != null) StopCoroutine(active);
            active = StartCoroutine(Routine(duration));
        }

        private IEnumerator Routine(float duration)
        {
            Time.timeScale = DipScale;
            yield return new WaitForSecondsRealtime(duration);
            if (Mathf.Approximately(Time.timeScale, DipScale)) Time.timeScale = 1f;
            active = null;
        }
    }
}
