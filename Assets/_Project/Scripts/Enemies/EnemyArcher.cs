using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// Ranged kiter: closes to shooting range, backs away if the player gets too
    /// close, and fires bolts on a cooldown while the player is in range.
    public class EnemyArcher : EnemyBase
    {
        [SerializeField] private Projectile projectilePrefab;

        private float nextShotTime;

        protected override void Behave(float distanceToTarget)
        {
            if (distanceToTarget > stats.aggroRadius)
            {
                Stop();
                return;
            }

            bool canSee = HasLineOfSight();

            if (distanceToTarget < stats.minDistance)
                MoveAwayFrom(target.position, stats.moveSpeed);
            else if (distanceToTarget > stats.attackRange || !canSee)
                MoveTowards(target.position, stats.moveSpeed); // reposition around cover
            else
                Stop();

            if (canSee && distanceToTarget <= stats.attackRange && Time.time >= nextShotTime && projectilePrefab != null)
            {
                nextShotTime = Time.time + stats.attackCooldown;
                FireProjectile(projectilePrefab, (Vector2)target.position - (Vector2)transform.position);
                Sfx.Play(SfxId.Bow, 0.45f); // audible warning the player can react to
            }
        }

        /// Don't shoot into pillars: anything solid and lifeless between us and the
        /// player blocks the shot.
        private bool HasLineOfSight()
        {
            foreach (var hit in Physics2D.LinecastAll(transform.position, target.position))
            {
                if (hit.collider.isTrigger) continue;
                if (hit.collider.attachedRigidbody != null &&
                    hit.collider.attachedRigidbody.gameObject == gameObject) continue;
                if (hit.collider.GetComponentInParent<Health>() != null) continue;
                if (hit.collider.GetComponentInParent<TopDownRPG.Items.Breakable>() != null) continue;
                return false;
            }
            return true;
        }
    }
}
