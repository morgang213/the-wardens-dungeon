using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// Stalks slowly, then telegraphs (red flash) and dashes in a straight line.
    /// Damage comes from contact during any phase, so a dash-by clips the player.
    public class EnemyCharger : EnemyBase
    {
        private enum Phase { Stalk, Windup, Charge, Recover }

        private static readonly Color WarnColor = new Color(1f, 0.45f, 0.35f);

        private Phase phase = Phase.Stalk;
        private float phaseEndsAt;
        private Vector2 chargeDirection;
        private SpriteRenderer spriteRenderer;
        private Color baseColor;

        protected override void Awake()
        {
            base.Awake();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        protected override void Behave(float distanceToTarget)
        {
            if (distanceToTarget <= stats.attackRange) TryMeleeAttack();

            switch (phase)
            {
                case Phase.Stalk:
                    if (distanceToTarget > stats.aggroRadius)
                    {
                        Stop();
                    }
                    else if (distanceToTarget <= stats.chargeRange)
                    {
                        phase = Phase.Windup;
                        phaseEndsAt = Time.time + stats.windupTime;
                        Stop();
                    }
                    else
                    {
                        MoveTowards(target.position, stats.moveSpeed * 0.6f);
                    }
                    break;

                case Phase.Windup:
                    Stop();
                    Telegraph();
                    if (Time.time >= phaseEndsAt)
                    {
                        chargeDirection = ((Vector2)target.position - (Vector2)transform.position).normalized;
                        phase = Phase.Charge;
                        phaseEndsAt = Time.time + stats.chargeDuration;
                        ResetColor();
                    }
                    break;

                case Phase.Charge:
                    body.linearVelocity = chargeDirection * stats.chargeSpeed;
                    if (Time.time >= phaseEndsAt)
                    {
                        phase = Phase.Recover;
                        phaseEndsAt = Time.time + stats.recoverTime;
                    }
                    break;

                case Phase.Recover:
                    Stop();
                    if (Time.time >= phaseEndsAt) phase = Phase.Stalk;
                    break;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (phase != Phase.Charge) return;
            var breakable = collision.collider.GetComponentInParent<TopDownRPG.Items.Breakable>();
            if (breakable != null) breakable.Break(); // charge straight through pots
        }

        private void Telegraph()
        {
            if (spriteRenderer != null)
                spriteRenderer.color = Color.Lerp(baseColor, WarnColor, Mathf.PingPong(Time.time * 8f, 1f));
        }

        private void ResetColor()
        {
            if (spriteRenderer != null) spriteRenderer.color = baseColor;
        }
    }
}
