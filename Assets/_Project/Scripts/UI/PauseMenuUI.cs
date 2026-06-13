using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TopDownRPG.UI
{
    /// ESC / Start pauses mid-run; R from the pause menu abandons the run and
    /// returns to the title. Wired by the editor bootstrap.
    public class PauseMenuUI : MonoBehaviour
    {
        public CanvasGroup group;

        private bool paused;
        private float resumeTimeScale = 1f;

        private void Update()
        {
            if (!RunStats.RunActive) return; // title screen owns the clock pre-run
            if (RunStats.Elapsed < 0.25f) return; // the keypress that started the run isn't a pause

            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;

            bool toggle = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                          (gamepad != null && gamepad.startButton.wasPressedThisFrame);
            if (toggle) SetPaused(!paused);

            if (paused && keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                SetPaused(false);
                RunStats.EndRun(); // abandon: next load is a fresh run with the title
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            }
        }

        private void SetPaused(bool value)
        {
            paused = value;
            if (value)
            {
                // Preserve cinematic slow-mo (e.g. the boss death) across a pause,
                // but treat transient hit-stop dips as full speed.
                resumeTimeScale = Time.timeScale >= 0.2f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = resumeTimeScale;
            }
            if (group != null)
            {
                group.alpha = value ? 1f : 0f;
                group.blocksRaycasts = value;
            }
        }

        private void OnDestroy()
        {
            if (paused) Time.timeScale = 1f; // never leave a reloading scene frozen
        }
    }
}
