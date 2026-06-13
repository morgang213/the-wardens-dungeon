using TopDownRPG.Core;
using TopDownRPG.Items;
using UnityEngine;

namespace TopDownRPG.Combat
{
    /// Short-lived damage volume spawned by an attack (e.g. the player's sword swing).
    [RequireComponent(typeof(Collider2D))]
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockbackForce = 6f;
        [SerializeField] private Faction targetFaction = Faction.Enemy;
        [SerializeField] private float lifetime = 0.15f;

        private void Start() => Destroy(gameObject, lifetime);

        /// Gear upgrades add damage at spawn time.
        public void Boost(int extraDamage) => damage += extraDamage;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health != null)
            {
                if (health.Faction != targetFaction) return;
                health.TakeDamage(new DamageInfo(damage, transform.position, knockbackForce));
                if (targetFaction == Faction.Enemy) // player landed a sword hit
                {
                    HitStop.Do();
                    CameraShake.Shake(0.12f, 0.15f);
                }
                return;
            }

            // Player attacks also smash pots.
            if (targetFaction == Faction.Enemy)
            {
                var breakable = other.GetComponentInParent<Breakable>();
                if (breakable != null) breakable.Break();
            }
        }
    }
}
