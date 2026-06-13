using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Player
{
    /// Dodge dash: burst of speed in the move (or facing) direction with brief
    /// invincibility. PlayerController yields velocity control while dashing.
    [RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
    public class PlayerDash : MonoBehaviour
    {
        [SerializeField] private float dashSpeed = 14f;
        [SerializeField] private float duration = 0.18f;
        [SerializeField] private float cooldown = 0.8f;
        [SerializeField] private float invincibility = 0.25f;

        public bool IsDashing => Time.time < dashEndsAt;

        private PlayerController controller;
        private Rigidbody2D body;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private InputAction dashAction;
        private Vector2 dashDirection;
        private float dashEndsAt;
        private float nextDashAt;
        private bool ghosted;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            dashAction = new InputAction("Dash", InputActionType.Button);
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding("<Gamepad>/rightShoulder");
            dashAction.AddBinding("<Gamepad>/buttonSouth");
        }

        private void OnEnable() => dashAction.Enable();
        private void OnDisable() => dashAction.Disable();

        private void Update()
        {
            if (Time.time >= nextDashAt && dashAction.WasPressedThisFrame())
            {
                dashDirection = controller.MoveInput.sqrMagnitude > 0.01f
                    ? controller.MoveInput.normalized
                    : controller.FacingDirection;
                dashEndsAt = Time.time + duration;
                nextDashAt = Time.time + cooldown;
                if (health != null) health.GrantInvincibility(invincibility);
                Sfx.Play(SfxId.Dash);
            }

            // ghost tint while dashing
            if (spriteRenderer != null && IsDashing != ghosted)
            {
                ghosted = IsDashing;
                var color = spriteRenderer.color;
                color.a = ghosted ? 0.6f : 1f;
                spriteRenderer.color = color;
            }
        }

        private void FixedUpdate()
        {
            if (IsDashing) body.linearVelocity = dashDirection * dashSpeed;
        }
    }
}
