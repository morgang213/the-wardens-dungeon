using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Shows the boss key icon in the HUD while the player carries it.
    [RequireComponent(typeof(Image))]
    public class KeyIconUI : MonoBehaviour
    {
        private Image icon;

        private void Awake()
        {
            icon = GetComponent<Image>();
            icon.enabled = false;
        }

        private void OnEnable()
        {
            GameEvents.BossKeyCollected += OnCollected;
            GameEvents.BossKeyUsed += OnUsed;
        }

        private void OnDisable()
        {
            GameEvents.BossKeyCollected -= OnCollected;
            GameEvents.BossKeyUsed -= OnUsed;
        }

        private void OnCollected() => icon.enabled = true;
        private void OnUsed() => icon.enabled = false;
    }
}
