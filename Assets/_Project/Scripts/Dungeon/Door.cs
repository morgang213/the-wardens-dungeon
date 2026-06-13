using System.Collections;
using TopDownRPG.Core;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    public enum DoorState { Open, CombatLocked, KeyLocked }

    /// A doorway between two rooms. Open = invisible and passable. CombatLocked =
    /// solid while a room fight is live. KeyLocked = solid until the player bumps it
    /// holding the boss key. Public fields are wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public class Door : MonoBehaviour
    {
        public DoorState initialState = DoorState.Open;
        public Color combatLockedColor = Color.white;
        public Color keyLockedColor = new Color(1f, 0.8f, 0.35f);

        public DoorState State { get; private set; }

        private SpriteRenderer spriteRenderer;
        private BoxCollider2D solidCollider;
        private bool pendingSolid; // closed visually, waiting for the player to step clear

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            solidCollider = GetComponent<BoxCollider2D>();
            Apply(initialState);
        }

        private void Update()
        {
            if (!pendingSolid || PlayerOverlaps()) return;
            solidCollider.enabled = true;
            pendingSolid = false;
        }

        private bool PlayerOverlaps()
        {
            foreach (var hit in Physics2D.OverlapBoxAll(transform.position, solidCollider.size * 1.1f, 0f))
                if (hit.GetComponentInParent<PlayerController>() != null)
                    return true;
            return false;
        }

        public void SetState(DoorState state)
        {
            if (state == State) return;
            Apply(state);
            if (state == DoorState.Open) Sfx.Play(SfxId.DoorOpen);
            else if (state == DoorState.CombatLocked)
            {
                Sfx.Play(SfxId.DoorSlam);
                CameraShake.Shake(0.08f, 0.2f);
            }
        }

        private void Apply(DoorState state)
        {
            State = state;
            bool closed = state != DoorState.Open;
            var tint = state == DoorState.KeyLocked ? keyLockedColor : combatLockedColor;

            // Visuals fade in/out (alpha only — scaling would also scale the collider).
            StopAllCoroutines();
            if (closed)
            {
                spriteRenderer.enabled = true;
                StartCoroutine(FadeSprite(tint, 0.45f, 1f, 0.12f, disableAfter: false));
            }
            else if (spriteRenderer.enabled)
            {
                StartCoroutine(FadeSprite(spriteRenderer.color, spriteRenderer.color.a, 0f, 0.1f, disableAfter: true));
            }

            // Never slam solid ON the player — show the door at once, but only
            // enable the collider when they're clear of the frame.
            if (closed && PlayerOverlaps())
            {
                solidCollider.enabled = false;
                pendingSolid = true;
            }
            else
            {
                solidCollider.enabled = closed;
                pendingSolid = false;
            }
        }

        private IEnumerator FadeSprite(Color tint, float fromAlpha, float toAlpha, float duration, bool disableAfter)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                tint.a = Mathf.Lerp(fromAlpha, toAlpha, t / duration);
                spriteRenderer.color = tint;
                yield return null;
            }
            tint.a = toAlpha;
            spriteRenderer.color = tint;
            if (disableAfter)
            {
                spriteRenderer.enabled = false;
                tint.a = 1f;
                spriteRenderer.color = tint;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (State != DoorState.KeyLocked) return;

            var inventory = collision.collider.GetComponentInParent<PlayerInventory>();
            if (inventory == null) return;

            if (inventory.HasBossKey)
            {
                inventory.UseBossKey();
                SetState(DoorState.Open);
                GameEvents.RaiseMessage("The Warden's door grinds open...");
            }
            else
            {
                Sfx.Play(SfxId.Locked);
                GameEvents.RaiseMessage("Locked tight. Clear the four chambers to break the seal.");
            }
        }
    }
}
