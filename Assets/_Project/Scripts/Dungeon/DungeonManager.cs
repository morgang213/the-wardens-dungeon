using System.Collections;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownRPG.Dungeon
{
    /// Tracks room clears, spawns the boss key when all chambers are done, moves the
    /// room-locked camera target, and restarts the dungeon after victory.
    /// Public fields are wired by the editor bootstrap.
    public class DungeonManager : MonoBehaviour
    {
        public Room[] rooms = new Room[0];
        public GameObject keyPickupPrefab;
        public Vector2 keySpawnPoint;
        public Transform cameraTarget;
        public float victoryRestartDelay = 9f;

        private int clearedCount;
        private int requiredCount;
        private bool keySpawned;

        private void Start()
        {
            requiredCount = 0;
            foreach (var room in rooms)
                if (room != null && room.CountsTowardKey)
                    requiredCount++;
        }

        private void OnEnable() => GameEvents.BossDefeated += OnBossDefeated;
        private void OnDisable() => GameEvents.BossDefeated -= OnBossDefeated;

        public void OnPlayerEnteredRoom(Room room)
        {
            GameEvents.RaiseRoomEntered(room.cameraFocus);
            if (cameraTarget == null) return;
            cameraTarget.position = new Vector3(room.cameraFocus.x, room.cameraFocus.y, cameraTarget.position.z);
        }

        public void NotifyRoomCleared(Room room)
        {
            GameEvents.RaiseRoomCleared(room.cameraFocus);
            if (!room.CountsTowardKey) return;

            clearedCount++;
            if (clearedCount >= requiredCount && !keySpawned)
            {
                keySpawned = true;
                if (keyPickupPrefab != null)
                    Instantiate(keyPickupPrefab, keySpawnPoint, Quaternion.identity);
                GameEvents.RaiseMessage("The seal shatters — a key appears in the Great Hall!");
            }
            else
            {
                GameEvents.RaiseMessage($"{room.roomName} cleared — {clearedCount}/{requiredCount} chambers done.");
            }
        }

        private void OnBossDefeated() => StartCoroutine(RestartAfterVictory());

        private IEnumerator RestartAfterVictory()
        {
            yield return new WaitForSeconds(victoryRestartDelay);
            RunStats.EndRun(); // next load shows the title screen with fresh stats
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
