using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    [RequireComponent(typeof(Text))]
    public class CoinCounterUI : MonoBehaviour
    {
        private Text label;
        private RectTransform rect;
        private int lastTotal;

        private void Awake()
        {
            label = GetComponent<Text>();
            rect = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            GameEvents.CoinsChanged += Refresh;
            Refresh(0);
        }

        private void OnDisable() => GameEvents.CoinsChanged -= Refresh;

        private void Update() =>
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one, Time.unscaledDeltaTime * 10f);

        private void Refresh(int total)
        {
            label.text = $"Coins: {total}";
            if (total > lastTotal) rect.localScale = Vector3.one * 1.25f; // pop on gain
            lastTotal = total;
        }
    }
}
