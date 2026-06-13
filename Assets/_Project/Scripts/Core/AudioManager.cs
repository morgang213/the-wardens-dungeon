using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Core
{
    /// Holds the generated SFX clips and answers global events that aren't owned by
    /// a single gameplay script (room cleared, victory). Wired by the bootstrap.
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public AudioClip[] clips = new AudioClip[0]; // indexed by SfxId

        private void Awake()
        {
            Sfx.Register(GetComponent<AudioSource>(), clips);
            AudioListener.volume = PlayerPrefs.GetInt("Muted", 0) == 1 ? 0f : 1f;
        }

        private bool lowHealth;
        private float nextBeatAt;

        private void OnEnable()
        {
            GameEvents.RoomCleared += OnRoomCleared;
            GameEvents.BossDefeated += OnBossDefeated;
            GameEvents.PlayerHealthChanged += OnPlayerHealthChanged;
        }

        private void OnDisable()
        {
            GameEvents.RoomCleared -= OnRoomCleared;
            GameEvents.BossDefeated -= OnBossDefeated;
            GameEvents.PlayerHealthChanged -= OnPlayerHealthChanged;
        }

        private void OnRoomCleared(Vector2 focus) => Sfx.Play(SfxId.Cleared);
        private void OnBossDefeated() => Sfx.Play(SfxId.Victory);

        private void OnPlayerHealthChanged(int current, int max) =>
            lowHealth = current > 0 && current <= 2;

        private void Update()
        {
            // M toggles mute (persisted)
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                bool nowMuted = AudioListener.volume > 0.5f;
                AudioListener.volume = nowMuted ? 0f : 1f;
                PlayerPrefs.SetInt("Muted", nowMuted ? 1 : 0);
                PlayerPrefs.Save();
                GameEvents.RaiseMessage(nowMuted ? "Sound muted (M to unmute)" : "Sound on");
            }

            // soft heartbeat while at death's door (not while paused/title)
            if (!lowHealth || Time.timeScale <= 0f || Time.unscaledTime < nextBeatAt) return;
            nextBeatAt = Time.unscaledTime + 1.1f;
            Sfx.Play(SfxId.Heartbeat, 0.7f);
        }
    }
}
