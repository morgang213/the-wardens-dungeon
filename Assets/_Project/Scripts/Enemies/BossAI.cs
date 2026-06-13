using System.Collections;
using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// The Warden: cycles chase → radial bolt volleys → charge. At half health it
    /// enrages (bigger volleys) and summons minions once. No Knockback component on
    /// the prefab, so it can't be stun-locked.
    public class BossAI : EnemyBase
    {
        [SerializeField] private Projectile boltPrefab;
        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private int volleyCount = 12;
        [SerializeField] private int enragedVolleyCount = 16;

        private enum Phase { Intro, Chase, VolleyWindup, Volley, ChargeWindup, Charge, Recover }

        private static readonly Color WarnColor = new Color(1f, 0.4f, 0.35f);
        private const float ChaseDuration = 2.5f;
        private const float VolleyInterval = 0.75f;
        private const float IntroDuration = 2.2f;

        private Phase phase = Phase.Intro;
        private bool dying;
        private float phaseEndsAt;
        private float nextVolleyAt;
        private int volleysFired;
        private Vector2 chargeDirection;
        private bool summoned;
        private SpriteRenderer spriteRenderer;
        private Color baseColor;

        private bool Enraged => health.Current * 2 <= health.Max;

        protected override void Awake()
        {
            base.Awake();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
            health.Changed += (current, max) => GameEvents.RaiseBossHealthChanged(current, max);
        }

        protected override void Start()
        {
            base.Start();
            phase = Phase.Intro;
            phaseEndsAt = Time.time + IntroDuration;
            health.GrantInvincibility(IntroDuration); // no free hits during the entrance
            GameEvents.RaiseBossIntroStarted();
            Sfx.Play(SfxId.Roar);
            CameraShake.Shake(0.25f, 0.6f);
        }

        protected override void Behave(float distanceToTarget)
        {
            if (!summoned && Enraged && minionPrefab != null)
            {
                summoned = true;
                Instantiate(minionPrefab, transform.position + new Vector3(1.6f, 0f), Quaternion.identity);
                Instantiate(minionPrefab, transform.position + new Vector3(-1.6f, 0f), Quaternion.identity);
                GameEvents.RaiseMessage("The Warden calls for aid!");
            }

            if (phase != Phase.Intro && distanceToTarget <= stats.attackRange) TryMeleeAttack();

            switch (phase)
            {
                case Phase.Intro:
                    Stop();
                    Telegraph();
                    if (Time.time >= phaseEndsAt)
                    {
                        ResetColor();
                        phase = Phase.Chase;
                        phaseEndsAt = Time.time + ChaseDuration;
                    }
                    break;

                case Phase.Chase:
                    MoveTowards(target.position, stats.moveSpeed);
                    if (Time.time >= phaseEndsAt)
                    {
                        phase = Phase.VolleyWindup;
                        phaseEndsAt = Time.time + stats.windupTime;
                        volleysFired = 0;
                        Stop();
                    }
                    break;

                case Phase.VolleyWindup:
                    Stop();
                    Telegraph();
                    if (Time.time >= phaseEndsAt)
                    {
                        phase = Phase.Volley;
                        nextVolleyAt = Time.time;
                        ResetColor();
                    }
                    break;

                case Phase.Volley:
                    Stop();
                    if (Time.time >= nextVolleyAt)
                    {
                        int count = Enraged ? enragedVolleyCount : volleyCount;
                        FireRing(count, volleysFired % 2 == 0 ? 0f : Mathf.PI / count);
                        volleysFired++;
                        nextVolleyAt = Time.time + VolleyInterval;
                    }
                    if (volleysFired >= (Enraged ? 3 : 2))
                    {
                        phase = Phase.ChargeWindup;
                        phaseEndsAt = Time.time + stats.windupTime;
                    }
                    break;

                case Phase.ChargeWindup:
                    Stop();
                    Telegraph();
                    if (Time.time >= phaseEndsAt)
                    {
                        chargeDirection = ((Vector2)target.position - (Vector2)transform.position).normalized;
                        phase = Phase.Charge;
                        phaseEndsAt = Time.time + stats.chargeDuration;
                        ResetColor();
                        CameraShake.Shake(0.18f, 0.35f);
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
                    if (Time.time >= phaseEndsAt)
                    {
                        phase = Phase.Chase;
                        phaseEndsAt = Time.time + ChaseDuration;
                    }
                    break;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (phase != Phase.Charge) return;
            var breakable = collision.collider.GetComponentInParent<TopDownRPG.Items.Breakable>();
            if (breakable != null) breakable.Break(); // the Warden doesn't stop for pottery
        }

        private void FireRing(int count, float angleOffset)
        {
            if (boltPrefab == null) return;
            Sfx.Play(SfxId.Bow, 0.6f);
            for (int i = 0; i < count; i++)
            {
                float angle = angleOffset + i * Mathf.PI * 2f / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                FireProjectile(boltPrefab, direction, 1.2f);
            }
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

        protected override void OnDied()
        {
            if (dying) return;
            dying = true;
            GameEvents.RaiseBossHealthChanged(0, health.Max);
            StartCoroutine(DeathSequence());
        }

        /// Slow-mo beat, clear the bullet hell, flash and crumble — then victory.
        private IEnumerator DeathSequence()
        {
            Stop();
            CameraShake.Shake(0.5f, 0.8f);
            Time.timeScale = 0.3f;
            yield return new WaitForSecondsRealtime(0.55f);
            Time.timeScale = 1f;

            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                Destroy(projectile.gameObject);

            for (int i = 0; i < 5; i++)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = i % 2 == 0 ? Color.white : baseColor;
                if (deathFxPrefab != null)
                    Instantiate(deathFxPrefab,
                        transform.position + (Vector3)(Random.insideUnitCircle * 0.9f), Quaternion.identity);
                Sfx.Play(SfxId.EnemyHurt, 0.5f);
                yield return new WaitForSecondsRealtime(0.18f);
            }

            RunStats.RecordVictory();
            GameEvents.RaiseBossDefeated();
            if (deathFxPrefab != null)
            {
                var finalPuff = Instantiate(deathFxPrefab, transform.position, Quaternion.identity);
                finalPuff.transform.localScale *= 2.2f;
            }
            Destroy(gameObject);
        }
    }
}
