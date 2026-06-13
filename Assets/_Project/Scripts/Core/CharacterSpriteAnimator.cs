using UnityEngine;

namespace TopDownRPG.Core
{
    /// Drives directional idle/walk frames from rigidbody velocity. Works for the
    /// player and every enemy — no Animator graph needed. Each direction array is
    /// [idle, walkA, walkB]; left-facing reuses the side frames via flipX.
    /// Frame arrays are wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
    public class CharacterSpriteAnimator : MonoBehaviour
    {
        public Sprite[] downFrames = new Sprite[0];
        public Sprite[] upFrames = new Sprite[0];
        public Sprite[] sideFrames = new Sprite[0];
        public float walkFps = 7f;
        public float minSpeed = 0.15f;

        private SpriteRenderer spriteRenderer;
        private Rigidbody2D body;
        private Vector2 facing = Vector2.down;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
        }

        private void LateUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            bool moving = velocity.sqrMagnitude > minSpeed * minSpeed;
            if (moving) facing = velocity;

            bool sideways = Mathf.Abs(facing.x) >= Mathf.Abs(facing.y);
            var frames = sideways ? sideFrames : facing.y > 0f ? upFrames : downFrames;
            if (frames == null || frames.Length < 3) return;

            spriteRenderer.flipX = sideways && facing.x < 0f;
            int frame = moving ? 1 + (int)(Time.time * walkFps) % 2 : 0;
            if (frames[frame] != null) spriteRenderer.sprite = frames[frame];
        }
    }
}
