using TopDownRPG.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6f;

        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public Vector2 MoveInput { get; private set; }

        private Rigidbody2D body;
        private Knockback knockback;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private PlayerDash dash;
        private InputAction moveAction;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            knockback = GetComponent<Knockback>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponent<Animator>();
            dash = GetComponent<PlayerDash>();

            // Actions are built in code so the prefab works without an .inputactions asset.
            moveAction = new InputAction("Move");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
        }

        private void OnEnable() => moveAction.Enable();
        private void OnDisable() => moveAction.Disable();

        private void Start()
        {
            if (health != null) health.Died += OnDied;
        }

        private void Update()
        {
            MoveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

            if (MoveInput.sqrMagnitude > 0.01f) FacingDirection = MoveInput.normalized;

            // CharacterSpriteAnimator owns sprite frames and flipX.
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("MoveX", FacingDirection.x);
                animator.SetFloat("MoveY", FacingDirection.y);
                animator.SetFloat("Speed", MoveInput.magnitude);
            }
        }

        private void FixedUpdate()
        {
            if (knockback != null && knockback.IsActive) return;
            if (dash != null && dash.IsDashing) return; // dash owns velocity
            body.linearVelocity = MoveInput * moveSpeed;
        }

        /// Shop upgrades (e.g. Swift Boots).
        public void MultiplySpeed(float factor) => moveSpeed *= factor;

        private void OnDied()
        {
            body.linearVelocity = Vector2.zero;
            // PlayerDeathSequence owns the death visuals.

            var combat = GetComponent<PlayerCombat>();
            if (combat != null) combat.enabled = false;
            var ranged = GetComponent<PlayerRangedAttack>();
            if (ranged != null) ranged.enabled = false;
            var bombs = GetComponent<PlayerBombs>();
            if (bombs != null) bombs.enabled = false;
            if (dash != null) dash.enabled = false;
            enabled = false;
        }
    }
}
