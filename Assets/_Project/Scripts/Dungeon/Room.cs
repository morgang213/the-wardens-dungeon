using TopDownRPG.Combat;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// One dungeon room. Spawns its enemies the first time the player walks in,
    /// locks its doors during the fight, and opens them when everything is dead.
    /// Public fields are wired by the editor bootstrap.
    [RequireComponent(typeof(BoxCollider2D))]
    public class Room : MonoBehaviour
    {
        public string roomName = "Room";
        public bool isBossRoom;
        public Door[] doors = new Door[0];
        public GameObject[] enemyPrefabs = new GameObject[0];
        public Vector2[] spawnPoints = new Vector2[0]; // world positions, parallel to enemyPrefabs
        public Vector2 cameraFocus;

        public bool Cleared { get; private set; }
        public bool CountsTowardKey => !isBossRoom && enemyPrefabs.Length > 0;

        private DungeonManager manager;
        private bool combatStarted;
        private int aliveCount;

        private void Start()
        {
            manager = FindFirstObjectByType<DungeonManager>();
            if (enemyPrefabs.Length == 0) Cleared = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;

            if (manager != null) manager.OnPlayerEnteredRoom(this);
            if (!Cleared && !combatStarted) StartCombat();
        }

        private void StartCombat()
        {
            combatStarted = true;
            foreach (var door in doors)
                if (door != null) door.SetState(DoorState.CombatLocked);

            aliveCount = enemyPrefabs.Length;
            for (int i = 0; i < enemyPrefabs.Length; i++)
            {
                var enemy = Instantiate(enemyPrefabs[i], spawnPoints[i], Quaternion.identity, transform);
                var enemyHealth = enemy.GetComponent<Health>();
                if (enemyHealth != null) enemyHealth.Died += OnEnemyDied;
                else aliveCount--;
            }

            if (aliveCount <= 0) ClearRoom();
        }

        private void OnEnemyDied()
        {
            if (--aliveCount <= 0 && !Cleared) ClearRoom();
        }

        private void ClearRoom()
        {
            Cleared = true;
            foreach (var door in doors)
                if (door != null) door.SetState(DoorState.Open);

            if (manager != null) manager.NotifyRoomCleared(this);
        }
    }
}
