using System;
using System.Collections;
using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Combat
{
    public enum Faction { Player, Enemy }

    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private Faction faction = Faction.Enemy;
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibilityDuration = 0.5f;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.35f, 0.35f);

        public event Action<int, int> Changed;
        public event Action Died;

        public Faction Faction => faction;
        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsDead => Current <= 0;

        private float invincibleUntil;
        private SpriteRenderer spriteRenderer;
        private Color baseColor;
        private Knockback knockback;
        private Coroutine flashRoutine;

        private void Awake()
        {
            Current = maxHealth;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
            knockback = GetComponent<Knockback>();
        }

        private void Start() => NotifyChanged();

        private bool flickering;

        private void Update()
        {
            // i-frame flicker (player only; enemies keep the red hit flash)
            if (faction != Faction.Player || spriteRenderer == null) return;

            bool invincible = !IsDead && Time.time < invincibleUntil;
            if (invincible)
            {
                flickering = true;
                spriteRenderer.enabled = Mathf.FloorToInt(Time.time * 18f) % 2 == 0;
            }
            else if (flickering)
            {
                flickering = false;
                spriteRenderer.enabled = true;
            }
        }

        /// Used by spawners that drive stats from data (e.g. EnemyStats assets).
        public void SetMaxHealth(int max, bool refill = true)
        {
            maxHealth = Mathf.Max(1, max);
            Current = refill ? maxHealth : Mathf.Min(Current, maxHealth);
            NotifyChanged();
        }

        /// Heart containers: grow the pool and heal the new amount.
        public void IncreaseMax(int amount)
        {
            maxHealth += amount;
            Current = Mathf.Min(maxHealth, Current + amount);
            NotifyChanged();
        }

        /// Dodge i-frames; never shortens invincibility already in effect.
        public void GrantInvincibility(float seconds) =>
            invincibleUntil = Mathf.Max(invincibleUntil, Time.time + seconds);

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead || Time.time < invincibleUntil) return;

            invincibleUntil = Time.time + invincibilityDuration;
            Current = Mathf.Max(0, Current - info.Amount);
            NotifyChanged();
            Sfx.Play(faction == Faction.Player ? SfxId.PlayerHurt : SfxId.EnemyHurt);
            if (faction == Faction.Player)
            {
                CameraShake.Shake(0.3f, 0.3f);
                HitStop.Do(0.05f);
            }

            if (knockback != null && info.KnockbackForce > 0f)
                knockback.PushAwayFrom(info.SourcePosition, info.KnockbackForce);

            if (spriteRenderer != null)
            {
                if (flashRoutine != null) StopCoroutine(flashRoutine);
                flashRoutine = StartCoroutine(FlashRoutine());
            }

            if (IsDead) HandleDeath();
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            NotifyChanged();
        }

        private void HandleDeath()
        {
            if (faction == Faction.Enemy) Sfx.Play(SfxId.EnemyDeath);
            Died?.Invoke();
            if (faction == Faction.Player) GameEvents.RaisePlayerDied();
        }

        private void NotifyChanged()
        {
            Changed?.Invoke(Current, maxHealth);
            if (faction == Faction.Player) GameEvents.RaisePlayerHealthChanged(Current, maxHealth);
        }

        private IEnumerator FlashRoutine()
        {
            spriteRenderer.color = hitFlashColor;
            yield return new WaitForSeconds(0.12f);
            spriteRenderer.color = baseColor;
            flashRoutine = null;
        }
    }
}
