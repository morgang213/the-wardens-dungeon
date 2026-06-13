using System.Collections.Generic;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Builds its row of heart images at runtime, driven by GameEvents.PlayerHealthChanged.
    public class HealthBarUI : MonoBehaviour
    {
        [SerializeField] private Sprite heartSprite;
        [SerializeField] private float heartSize = 48f;
        [SerializeField] private float spacing = 8f;
        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.2f);

        private readonly List<Image> hearts = new List<Image>();
        private int current;
        private int max;

        private void OnEnable() => GameEvents.PlayerHealthChanged += Refresh;
        private void OnDisable() => GameEvents.PlayerHealthChanged -= Refresh;

        private void Refresh(int newCurrent, int newMax)
        {
            current = newCurrent;
            max = newMax;
            while (hearts.Count < max) hearts.Add(CreateHeart(hearts.Count));
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].gameObject.SetActive(i < max);
        }

        private void Update()
        {
            // filled hearts pulse red when nearly dead
            bool low = current > 0 && current <= 2;
            Color filled = low
                ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), Mathf.PingPong(Time.unscaledTime * 3f, 1f))
                : Color.white;

            for (int i = 0; i < hearts.Count; i++)
                hearts[i].color = i < current ? filled : emptyColor;
        }

        private Image CreateHeart(int index)
        {
            var go = new GameObject($"Heart{index}", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(heartSize, heartSize);
            rect.anchoredPosition = new Vector2(index * (heartSize + spacing), 0f);

            var image = go.GetComponent<Image>();
            image.sprite = heartSprite;
            return image;
        }
    }
}
