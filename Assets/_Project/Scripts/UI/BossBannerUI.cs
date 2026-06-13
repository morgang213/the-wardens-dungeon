using System.Collections;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// "THE WARDEN" splash during the boss intro. Wired by the editor bootstrap.
    public class BossBannerUI : MonoBehaviour
    {
        public CanvasGroup group;
        public Text label;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void OnEnable() => GameEvents.BossIntroStarted += OnIntro;
        private void OnDisable() => GameEvents.BossIntroStarted -= OnIntro;

        private void OnIntro()
        {
            StopAllCoroutines();
            StartCoroutine(Banner());
        }

        private IEnumerator Banner()
        {
            if (group == null) yield break;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                group.alpha = t / 0.3f;
                yield return null;
            }
            group.alpha = 1f;
            yield return new WaitForSeconds(1.4f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                group.alpha = 1f - t / 0.5f;
                yield return null;
            }
            group.alpha = 0f;
        }
    }
}
