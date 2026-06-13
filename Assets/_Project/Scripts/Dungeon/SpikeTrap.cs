using TopDownRPG.Combat;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// Hallway floor spikes on a readable cycle: dim (safe) → warm half-raised
    /// (warning) → fully extended (1 damage). Phase offsets stagger neighboring
    /// traps so there is always a safe path; dash i-frames also clear them.
    /// Wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class SpikeTrap : MonoBehaviour
    {
        public Sprite upSprite;
        public Sprite downSprite;
        public float period = 2.6f;
        public float extendedDuration = 1.0f;
        public float warningDuration = 0.4f;
        public float phaseOffset;
        public int damage = 1;
        public float knockbackForce = 4f;

        public bool Extended { get; private set; }

        private static readonly Color SafeTint = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color WarnTint = new Color(1f, 0.7f, 0.45f, 0.9f);

        private SpriteRenderer spriteRenderer;

        private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            float t = (Time.time + phaseOffset) % period;
            float warnStart = period - extendedDuration - warningDuration;
            float extendStart = period - extendedDuration;

            if (t >= extendStart)
            {
                Extended = true;
                spriteRenderer.sprite = upSprite;
                spriteRenderer.color = Color.white;
            }
            else if (t >= warnStart)
            {
                Extended = false;
                spriteRenderer.sprite = downSprite;
                spriteRenderer.color = WarnTint;
            }
            else
            {
                Extended = false;
                spriteRenderer.sprite = downSprite;
                spriteRenderer.color = SafeTint;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!Extended) return;
            var health = other.GetComponentInParent<Health>();
            if (health == null || health.Faction != Faction.Player) return;
            health.TakeDamage(new DamageInfo(damage, transform.position, knockbackForce));
        }
    }
}
