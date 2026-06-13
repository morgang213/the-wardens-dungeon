using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Small top-center readout: run timer and lives lost.
    [RequireComponent(typeof(Text))]
    public class RunHudUI : MonoBehaviour
    {
        private Text label;

        private void Awake() => label = GetComponent<Text>();

        private void Update()
        {
            if (!RunStats.RunActive)
            {
                label.text = string.Empty;
                return;
            }
            int seconds = (int)RunStats.Elapsed;
            label.text = $"{seconds / 60:00}:{seconds % 60:00}   Lives lost: {RunStats.Deaths}";
        }
    }
}
