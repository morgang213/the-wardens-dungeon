using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Combat
{
    /// Straight-line projectile (player arrows, enemy bolts).
    /// Dies on walls and on hitting its target faction; passes through everything else.
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockbackForce = 3f;
        [SerializeField] private Faction targetFaction = Faction.Player;
        [SerializeField] private float lifetime = 2f;

        private Rigidbody2D body;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        private void Start() => Destroy(gameObject, lifetime);

        /// Gear upgrades add damage at spawn time.
        public void Boost(int extraDamage) => damage += extraDamage;

        public void Launch(Vector2 direction, float speed)
        {
            direction = direction.sqrMagnitude < 0.0001f ? Vector2.right : direction.normalized;
            transform.right = direction;
            body.linearVelocity = direction * speed;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health != null)
            {
                if (health.Faction != targetFaction) return; // pass through allies
                health.TakeDamage(new DamageInfo(damage, transform.position, knockbackForce));
                if (targetFaction == Faction.Enemy) HitStop.Do(0.03f); // player arrow connected
                Destroy(gameObject);
                return;
            }

            // Player arrows smash pots.
            if (targetFaction == Faction.Enemy)
            {
                var breakable = other.GetComponentInParent<TopDownRPG.Items.Breakable>();
                if (breakable != null)
                {
                    breakable.Break();
                    Destroy(gameObject);
                    return;
                }
            }

            // Solid geometry (walls, closed doors) stops projectiles; other triggers don't.
            if (!other.isTrigger) Destroy(gameObject);
        }
    }
}
