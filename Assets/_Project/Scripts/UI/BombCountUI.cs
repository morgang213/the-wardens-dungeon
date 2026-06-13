using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Bomb icon + count in the HUD; hidden while the player has none.
    /// Wired by the editor bootstrap.
    public class BombCountUI : MonoBehaviour
    {
        public Image icon;
        public Text countLabel;

        private void Awake() => Refresh(0);

        private void OnEnable() => GameEvents.BombsChanged += Refresh;
        private void OnDisable() => GameEvents.BombsChanged -= Refresh;

        private void Refresh(int count)
        {
            bool show = count > 0;
            if (icon != null) icon.enabled = show;
            if (countLabel != null) countLabel.text = show ? count.ToString() : string.Empty;
        }
    }
}
