using TopDownRPG.Combat;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// A slow flame orb circling a fixed waypoint loop. Fully predictable, 1 contact
    /// damage — hallway flavor, not a killer. Wired by the editor bootstrap.
    public class PatrolFlame : MonoBehaviour
    {
        public Vector2[] waypoints = new Vector2[0];
        public float speed = 2.2f;
        public int damage = 1;
        public float knockbackForce = 5f;
        public float startOffset; // distance along the loop, desyncs multiple flames

        private int targetIndex;

        private void Start()
        {
            if (waypoints.Length == 0) return;
            transform.position = waypoints[0];
            float remaining = startOffset;
            while (remaining > 0f)
            {
                Vector2 next = waypoints[targetIndex];
                float leg = Vector2.Distance(transform.position, next);
                if (leg > remaining)
                {
                    transform.position = Vector2.MoveTowards(transform.position, next, remaining);
                    break;
                }
                transform.position = next;
                remaining -= leg;
                targetIndex = (targetIndex + 1) % waypoints.Length;
            }
        }

        private void Update()
        {
            if (waypoints.Length == 0) return;
            Vector2 target = waypoints[targetIndex];
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
            if (Vector2.Distance(transform.position, target) < 0.05f)
                targetIndex = (targetIndex + 1) % waypoints.Length;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health == null || health.Faction != Faction.Player) return;
            health.TakeDamage(new DamageInfo(damage, transform.position, knockbackForce));
        }
    }
}
