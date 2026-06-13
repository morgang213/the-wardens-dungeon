using UnityEngine;

namespace TopDownRPG.Core
{
    /// Indexes into AudioManager.clips — keep order in sync with the bootstrap.
    public enum SfxId
    {
        Sword = 0, Bow, Dash, PlayerHurt, EnemyHurt, EnemyDeath,
        Coin, Heart, Key, DoorOpen, DoorSlam, Locked,
        PotBreak, Roar, Cleared, Victory, Explosion,
        Heartbeat, PlayerDeath,
    }

    /// Static facade so any gameplay script can fire a sound in one line.
    /// AudioManager registers the source + clips on scene load.
    public static class Sfx
    {
        private static AudioSource source;
        private static AudioClip[] clips;

        public static void Register(AudioSource newSource, AudioClip[] newClips)
        {
            source = newSource;
            clips = newClips;
        }

        public static void Play(SfxId id, float volume = 0.9f)
        {
            if (source == null || clips == null) return;
            int index = (int)id;
            if (index < clips.Length && clips[index] != null)
                source.PlayOneShot(clips[index], volume);
        }
    }
}
