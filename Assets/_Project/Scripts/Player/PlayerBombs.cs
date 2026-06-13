using TopDownRPG.Items;
using TopDownRPG.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownRPG.Player
{
    /// Places a purchased bomb at the player's feet.
    [RequireComponent(typeof(PlayerController), typeof(PlayerInventory))]
    public class PlayerBombs : MonoBehaviour
    {
        [SerializeField] private Bomb bombPrefab;

        private PlayerInventory inventory;
        private InputAction placeAction;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();

            placeAction = new InputAction("PlaceBomb", InputActionType.Button);
            placeAction.AddBinding("<Keyboard>/q");
            placeAction.AddBinding("<Gamepad>/buttonNorth");
        }

        private void OnEnable() => placeAction.Enable();
        private void OnDisable() => placeAction.Disable();

        private void Update()
        {
            if (bombPrefab == null || !placeAction.WasPressedThisFrame()) return;
            if (!inventory.UseBomb()) return;
            Instantiate(bombPrefab, transform.position, Quaternion.identity);
        }
    }
}
