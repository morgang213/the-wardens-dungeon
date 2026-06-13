using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerRangedAttack : MonoBehaviour
    {
        [SerializeField] private Projectile arrowPrefab;
        [SerializeField] private float cooldown = 0.55f;
        [SerializeField] private float projectileSpeed = 13f;
        [SerializeField] private float spawnOffset = 0.6f;

        private PlayerController controller;
        private InputAction fireAction;
        private float nextFireTime;
        private int bonusDamage;

        /// Golden Bow pickup: faster firing, harder-hitting arrows.
        public void UpgradeBow()
        {
            cooldown *= 0.55f;
            bonusDamage += 1;
        }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();

            fireAction = new InputAction("Fire", InputActionType.Button);
            fireAction.AddBinding("<Keyboard>/e");
            fireAction.AddBinding("<Mouse>/rightButton");
            fireAction.AddBinding("<Gamepad>/buttonEast");
        }

        private void OnEnable() => fireAction.Enable();
        private void OnDisable() => fireAction.Disable();

        private void Update()
        {
            if (arrowPrefab == null || Time.time < nextFireTime) return;
            if (!fireAction.WasPressedThisFrame()) return;

            nextFireTime = Time.time + cooldown;
            Sfx.Play(SfxId.Bow);

            Vector2 direction = controller.FacingDirection;
            Vector2 spawnPosition = (Vector2)transform.position + direction * spawnOffset;
            var arrow = Instantiate(arrowPrefab, spawnPosition, Quaternion.identity);
            if (bonusDamage > 0) arrow.Boost(bonusDamage);
            arrow.Launch(direction, projectileSpeed);
        }
    }
}
