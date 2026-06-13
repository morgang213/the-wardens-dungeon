using System.Collections;
using UnityEngine;

namespace TopDownRPG.Core
{
    /// Two looping music beds with event-driven crossfades: the dungeon loop plays
    /// from the title screen on, the boss track takes over for the Warden, and
    /// everything dips out on death. Clips are wired by the editor bootstrap.
    public class MusicManager : MonoBehaviour
    {
        public AudioClip dungeonLoop;
        public AudioClip bossLoop;
        public float dungeonVolume = 0.35f;
        public float bossVolume = 0.5f;

        private AudioSource dungeonSource;
        private AudioSource bossSource;
        private Coroutine fade;

        private void Awake()
        {
            dungeonSource = CreateSource(dungeonLoop, dungeonVolume);
            bossSource = CreateSource(bossLoop, 0f);
            if (dungeonSource != null) dungeonSource.Play();
        }

        private AudioSource CreateSource(AudioClip clip, float volume)
        {
            if (clip == null) return null;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        private void OnEnable()
        {
            GameEvents.BossIntroStarted += OnBossIntro;
            GameEvents.BossDefeated += OnBossDefeated;
            GameEvents.PlayerDied += OnPlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.BossIntroStarted -= OnBossIntro;
            GameEvents.BossDefeated -= OnBossDefeated;
            GameEvents.PlayerDied -= OnPlayerDied;
        }

        private void OnBossIntro()
        {
            if (bossSource != null && !bossSource.isPlaying) bossSource.Play();
            StartFade(0f, bossVolume, 1.2f);
        }

        private void OnBossDefeated() => StartFade(dungeonVolume * 0.7f, 0f, 2.5f);

        private void OnPlayerDied() => StartFade(0f, 0f, 1.4f);

        private void StartFade(float dungeonTarget, float bossTarget, float seconds)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(dungeonTarget, bossTarget, seconds));
        }

        private IEnumerator Crossfade(float dungeonTarget, float bossTarget, float seconds)
        {
            float dungeonFrom = dungeonSource != null ? dungeonSource.volume : 0f;
            float bossFrom = bossSource != null ? bossSource.volume : 0f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float f = t / seconds;
                if (dungeonSource != null) dungeonSource.volume = Mathf.Lerp(dungeonFrom, dungeonTarget, f);
                if (bossSource != null) bossSource.volume = Mathf.Lerp(bossFrom, bossTarget, f);
                yield return null;
            }
            if (dungeonSource != null) dungeonSource.volume = dungeonTarget;
            if (bossSource != null)
            {
                bossSource.volume = bossTarget;
                if (Mathf.Approximately(bossTarget, 0f)) bossSource.Stop();
            }
            fade = null;
        }
    }
}
