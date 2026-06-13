using System;

namespace TopDownRPG.Core
{
    /// Central runtime events so UI and game flow never hold direct scene references.
    public static class GameEvents
    {
        public static event Action<int, int> PlayerHealthChanged; // current, max
        public static event Action<int> CoinsChanged;             // new total
        public static event Action<int> BombsChanged;             // new total
        public static event Action PlayerDied;

        public static event Action<UnityEngine.Vector2> RoomEntered; // room camera focus
        public static event Action<UnityEngine.Vector2> RoomCleared; // room camera focus

        public static event Action<string> MessageShown;          // transient HUD message
        public static event Action<int, int> BossHealthChanged;   // current, max
        public static event Action BossIntroStarted;
        public static event Action BossDefeated;
        public static event Action BossKeyCollected;
        public static event Action BossKeyUsed;

        public static void RaisePlayerHealthChanged(int current, int max) => PlayerHealthChanged?.Invoke(current, max);
        public static void RaiseCoinsChanged(int total) => CoinsChanged?.Invoke(total);
        public static void RaiseBombsChanged(int total) => BombsChanged?.Invoke(total);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();

        public static void RaiseRoomEntered(UnityEngine.Vector2 focus) => RoomEntered?.Invoke(focus);
        public static void RaiseRoomCleared(UnityEngine.Vector2 focus) => RoomCleared?.Invoke(focus);

        public static void RaiseMessage(string message) => MessageShown?.Invoke(message);
        public static void RaiseBossHealthChanged(int current, int max) => BossHealthChanged?.Invoke(current, max);
        public static void RaiseBossIntroStarted() => BossIntroStarted?.Invoke();
        public static void RaiseBossDefeated() => BossDefeated?.Invoke();
        public static void RaiseBossKeyCollected() => BossKeyCollected?.Invoke();
        public static void RaiseBossKeyUsed() => BossKeyUsed?.Invoke();
    }
}
