using System.Collections.Generic;
using TopDownRPG.Combat;
using TopDownRPG.Core;
using TopDownRPG.Dungeon;
using UnityEngine;

namespace TopDownRPG.Items
{
    /// Placed bomb: flashing fuse, then an explosion that damages every faction,
    /// smashes pots, and shatters cracked walls. Wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer))]
    public class Bomb : MonoBehaviour
    {
        public float fuseTime = 2f;
        public float radius = 2.1f;
        public int damage = 3;
        public float knockbackForce = 8f;
        public GameObject explosionFxPrefab;

        private SpriteRenderer spriteRenderer;
        private Color baseColor;
        private float plantedAt;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseColor = spriteRenderer.color;
            plantedAt = Time.time;
        }

        private void Update()
        {
            float remaining = fuseTime - (Time.time - plantedAt);
            if (remaining <= 0f)
            {
                Explode();
                return;
            }
            // flash faster as it gets close
            float rate = remaining < 0.7f ? 14f : 5f;
            spriteRenderer.color = Color.Lerp(baseColor, Color.red, Mathf.PingPong(Time.time * rate, 1f));
        }

        private void Explode()
        {
            Sfx.Play(SfxId.Explosion);
            CameraShake.Shake(0.45f, 0.35f);
            if (explosionFxPrefab != null)
                Instantiate(explosionFxPrefab, transform.position, Quaternion.identity);

            var damaged = new HashSet<Object>();
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, radius))
            {
                var health = hit.GetComponentInParent<Health>();
                if (health != null && damaged.Add(health))
                {
                    health.TakeDamage(new DamageInfo(damage, transform.position, knockbackForce));
                    continue;
                }
                var breakable = hit.GetComponentInParent<Breakable>();
                if (breakable != null && damaged.Add(breakable))
                {
                    breakable.Break();
                    continue;
                }
                var crackedWall = hit.GetComponentInParent<CrackedWall>();
                if (crackedWall != null && damaged.Add(crackedWall))
                    crackedWall.Shatter();
            }

            Destroy(gameObject);
        }
    }
}
