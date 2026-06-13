using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownRPG.UI
{
    /// Zelda dungeon map: one cell per room, laid out by room grid position.
    /// Rooms are identified by their camera focus (world center), which the
    /// DungeonManager broadcasts on entry/clear. Wired by the editor bootstrap.
    public class MinimapUI : MonoBehaviour
    {
        public Vector2[] roomFoci = new Vector2[0];
        public bool[] bossFlags = new bool[0];
        public bool[] secretFlags = new bool[0]; // hidden on the map until visited
        public float cellWidth = 34f;
        public float cellHeight = 24f;
        public float gap = 4f;

        private static readonly Color Unvisited = new Color(0.12f, 0.12f, 0.18f, 0.45f);
        private static readonly Color Visited = new Color(0.5f, 0.53f, 0.66f, 0.85f);
        private static readonly Color ClearedColor = new Color(0.36f, 0.66f, 0.42f, 0.9f);
        private static readonly Color BossColor = new Color(0.72f, 0.28f, 0.28f, 0.9f);

        private Image[] cells;
        private Color[] cellColors;
        private bool[] visited;
        private bool[] cleared;
        private int current = -1;

        private void Awake()
        {
            cells = new Image[roomFoci.Length];
            cellColors = new Color[roomFoci.Length];
            visited = new bool[roomFoci.Length];
            cleared = new bool[roomFoci.Length];

            for (int i = 0; i < roomFoci.Length; i++)
            {
                // Recover grid coords from the room's world center (24x14 rooms).
                int col = Mathf.RoundToInt((roomFoci[i].x - 12f) / 24f) + 3; // -3..2 → 0..5
                int row = Mathf.RoundToInt((roomFoci[i].y - 7f) / 14f);      // 0..1

                var go = new GameObject($"Cell{i}", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 1f);
                rect.sizeDelta = new Vector2(cellWidth, cellHeight);
                rect.anchoredPosition = new Vector2(
                    -(5 - col) * (cellWidth + gap),
                    -(1 - row) * (cellHeight + gap));

                cells[i] = go.GetComponent<Image>();
            }

            Refresh();
        }

        private void OnEnable()
        {
            GameEvents.RoomEntered += OnRoomEntered;
            GameEvents.RoomCleared += OnRoomCleared;
        }

        private void OnDisable()
        {
            GameEvents.RoomEntered -= OnRoomEntered;
            GameEvents.RoomCleared -= OnRoomCleared;
        }

        private void OnRoomEntered(Vector2 focus)
        {
            int index = IndexOf(focus);
            if (index < 0) return;
            visited[index] = true;
            current = index;
            Refresh();
        }

        private void OnRoomCleared(Vector2 focus)
        {
            int index = IndexOf(focus);
            if (index < 0) return;
            cleared[index] = true;
            Refresh();
        }

        private int IndexOf(Vector2 focus)
        {
            for (int i = 0; i < roomFoci.Length; i++)
                if ((roomFoci[i] - focus).sqrMagnitude < 1f)
                    return i;
            return -1;
        }

        private void Refresh()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                bool secret = secretFlags.Length > i && secretFlags[i];
                cells[i].enabled = !secret || visited[i]; // secrets stay off the map

                Color color;
                if (cleared[i]) color = ClearedColor;
                else if (visited[i])
                    color = secret ? new Color(0.85f, 0.7f, 0.3f, 0.9f)
                        : bossFlags.Length > i && bossFlags[i] ? BossColor : Visited;
                else color = Unvisited;

                if (i == current)
                {
                    color = Color.Lerp(color, Color.white, 0.35f);
                    color.a = 1f;
                }
                cellColors[i] = color;
                cells[i].color = color;
            }
        }

        private void Update()
        {
            // gentle pulse on the cell you're standing in
            if (current < 0 || cells == null || current >= cells.Length) return;
            cells[current].color = Color.Lerp(cellColors[current], Color.white,
                0.25f * Mathf.PingPong(Time.unscaledTime * 1.6f, 1f));
        }
    }
}
