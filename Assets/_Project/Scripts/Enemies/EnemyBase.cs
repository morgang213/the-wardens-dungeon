using TopDownRPG.Combat;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// Shared plumbing for all enemy behaviors: stats wiring, target acquisition,
    /// knockback handling, contact attacks, projectiles, and death drops.
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected EnemyStats stats;
        [SerializeField] private GameObject dropPrefab;
        [SerializeField, Range(0f, 1f)] private float dropChance = 0.5f;
        [SerializeField] protected GameObject deathFxPrefab;

        protected Rigidbody2D body;
        protected Health health;
        protected Knockback knockback;
        protected Transform target;
        protected Health targetHealth;

        private float nextMeleeTime;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            knockback = GetComponent<Knockback>();
        }

        protected virtual void Start()
        {
            if (stats == null)
            {
                Debug.LogError($"{name}: EnemyStats not assigned — AI disabled.", this);
                enabled = false;
                return;
            }

            health.SetMaxHealth(stats.maxHealth);
            health.Died += OnDied;

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                target = player.transform;
                targetHealth = player.GetComponent<Health>();
            }
        }

        protected bool TargetAlive => target != null && targetHealth != null && !targetHealth.IsDead;

        private void FixedUpdate()
        {
            if (stats == null || health.IsDead || !TargetAlive)
            {
                Stop();
                return;
            }
            if (knockback != null && knockback.IsActive) return;

            Behave(Vector2.Distance(transform.position, target.position));
            ApplySeparation();
        }

        /// Gentle mutual repulsion so enemies fan out instead of stacking into a blob.
        private void ApplySeparation()
        {
            Vector2 push = Vector2.zero;
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 0.7f))
            {
                var other = hit.GetComponentInParent<EnemyBase>();
                if (other == null || other == this) continue;
                Vector2 away = (Vector2)transform.position - (Vector2)other.transform.position;
                float distance = Mathf.Max(away.magnitude, 0.3f);
                push += away.normalized / distance;
            }
            if (push == Vector2.zero) return;
            body.linearVelocity += Vector2.ClampMagnitude(push * 1.2f, 2.5f);
        }

        protected abstract void Behave(float distanceToTarget);

        protected void Stop() => body.linearVelocity = Vector2.zero;

        protected void MoveTowards(Vector2 point, float speed)
        {
            Vector2 direction = (point - (Vector2)transform.position).normalized;
            body.linearVelocity = direction * speed;
        }

        protected void MoveAwayFrom(Vector2 point, float speed)
        {
            Vector2 direction = ((Vector2)transform.position - point).normalized;
            body.linearVelocity = direction * speed;
        }

        protected void TryMeleeAttack()
        {
            if (Time.time < nextMeleeTime) return;
            nextMeleeTime = Time.time + stats.attackCooldown;
            targetHealth.TakeDamage(new DamageInfo(stats.contactDamage, transform.position, stats.knockbackForce));
        }

        protected Projectile FireProjectile(Projectile prefab, Vector2 direction, float spawnOffset = 0.8f)
        {
            direction = direction.normalized;
            var projectile = Instantiate(prefab,
                (Vector2)transform.position + direction * spawnOffset, Quaternion.identity);
            projectile.Launch(direction, stats.projectileSpeed);
            return projectile;
        }

        protected virtual void OnDied()
        {
            if (deathFxPrefab != null)
                Instantiate(deathFxPrefab, transform.position, Quaternion.identity);
            if (dropPrefab != null && Random.value <= dropChance)
            {
                var drop = Instantiate(dropPrefab, transform.position, Quaternion.identity);
                var pickup = drop.GetComponent<Items.Pickup>();
                if (pickup != null) pickup.Hop();
            }
            Destroy(gameObject);
        }
    }
}
