using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownRPG.Tests
{
    /// Runtime physics regression tests: the scene YAML can look perfect while the
    /// composite wall collider produces nothing at runtime — only an actual play-mode
    /// query proves walls are solid. Uses no game types (plain UnityEngine APIs only).
    public class WallCollisionTests
    {
        [UnityTest]
        public IEnumerator Walls_And_Pillars_Are_Solid()
        {
            SceneManager.LoadScene("Dungeon");
            yield return null;                 // let the scene finish loading
            Time.timeScale = 1f;               // the title screen freezes the clock
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // 1. Outer wall interior (hub corner cell (0,0)) — Polygons geometry means
            //    points inside walls must overlap a collider.
            var wallHit = Physics2D.OverlapPoint(new Vector2(0.5f, 0.5f));
            if (wallHit == null) LogRoomColliders();
            Assert.IsNotNull(wallHit, "Outer wall at (0.5, 0.5) has no solid collider.");

            // 2. Pillar interior (hub pillar spans x 4..6, y 3..5).
            var pillarHit = Physics2D.OverlapPoint(new Vector2(5f, 4f));
            Assert.IsNotNull(pillarHit, "Hub pillar at (5, 4) has no solid collider.");

            // 3. A ray from the hub center toward the west wall must stop at the wall
            //    face (x = 1), i.e. within ~11.2 units of (12, 7).
            var ray = Physics2D.Raycast(new Vector2(12f, 7f), Vector2.left, 30f);
            Assert.IsNotNull(ray.collider, "Raycast from hub center hit nothing at all.");
            Assert.Less(ray.distance, 11.5f,
                $"Raycast flew {ray.distance:F2}u — past where the west wall should be (hit {ray.collider.name}).");
        }

        private static void LogRoomColliders()
        {
            var found = Physics2D.OverlapAreaAll(new Vector2(-1f, -1f), new Vector2(25f, 15f));
            var sb = new StringBuilder($"Colliders overlapping the hub region ({found.Length}):\n");
            foreach (var c in found)
                sb.AppendLine($"  {c.gameObject.name} ({c.GetType().Name}) enabled={c.enabled} trigger={c.isTrigger}");
            Debug.Log(sb.ToString());
        }
    }
}
