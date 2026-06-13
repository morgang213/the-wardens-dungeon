using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private Hitbox hitboxPrefab;
        [SerializeField] private float attackOffset = 0.85f;
        [SerializeField] private float attackCooldown = 0.35f;

        private PlayerController controller;
        private InputAction attackAction;
        private float nextAttackTime;
        private int bonusDamage;

        /// Master Sword pickup.
        public void UpgradeSword() => bonusDamage += 2;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/space");
            attackAction.AddBinding("<Mouse>/leftButton");
            attackAction.AddBinding("<Gamepad>/buttonWest");
        }

        private void OnEnable() => attackAction.Enable();
        private void OnDisable() => attackAction.Disable();

        private void Update()
        {
            if (hitboxPrefab == null || Time.time < nextAttackTime) return;
            if (!attackAction.WasPressedThisFrame()) return;

            nextAttackTime = Time.time + attackCooldown;
            Sfx.Play(SfxId.Sword);

            Vector2 direction = controller.FacingDirection;
            Vector2 spawnPosition = (Vector2)transform.position + direction * attackOffset;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var hitbox = Instantiate(hitboxPrefab, spawnPosition, Quaternion.Euler(0f, 0f, angle));
            if (bonusDamage > 0) hitbox.Boost(bonusDamage);
            var swing = hitbox.GetComponent<SwingArc>();
            if (swing != null) swing.Configure(transform.position, angle);
        }
    }
}
