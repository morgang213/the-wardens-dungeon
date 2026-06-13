using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.UI
{
    /// Bottom-center boss bar. Hidden until the first BossHealthChanged event
    /// (i.e. until the boss spawns), hidden again when the boss dies.
    /// Public fields are wired by the editor bootstrap.
    public class BossHealthBarUI : MonoBehaviour
    {
        public RectTransform fill;
        public CanvasGroup group;
        public float fullWidth = 500f;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void OnEnable() => GameEvents.BossHealthChanged += Refresh;
        private void OnDisable() => GameEvents.BossHealthChanged -= Refresh;

        private void Refresh(int current, int max)
        {
            if (group != null) group.alpha = current > 0 ? 1f : 0f;
            if (fill != null && max > 0)
                fill.sizeDelta = new Vector2(fullWidth * current / max, fill.sizeDelta.y);
        }
    }
}
