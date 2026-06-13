using TopDownRPG.Combat;
using TopDownRPG.Core;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    public enum ShopItemType { HeartContainer, SwiftBoots, Bomb }

    /// Zelda-style touch-to-buy: walk onto the pedestal with enough coins and the
    /// upgrade applies. Public fields are wired by the editor bootstrap.
    [RequireComponent(typeof(Collider2D))]
    public class ShopPedestal : MonoBehaviour
    {
        public ShopItemType itemType = ShopItemType.HeartContainer;
        public int price = 10;
        public string displayName = "Heart Container";
        public bool oneTime = true; // bombs are restockable
        public TextMesh priceLabel;

        private static readonly Color Affordable = new Color(0.55f, 0.95f, 0.55f);
        private static readonly Color TooExpensive = new Color(1f, 0.5f, 0.4f);

        private PlayerInventory playerInventory;
        private bool sold;

        private void Start()
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) playerInventory = player.GetComponent<PlayerInventory>();
        }

        private void Update()
        {
            if (priceLabel == null || playerInventory == null) return;
            priceLabel.color = playerInventory.Coins >= price ? Affordable : TooExpensive;
        }
        private float nextMessageAt; // don't spam "not enough coins" while standing on it

        // Purchases happen on step-ON only — standing on a restockable pedestal
        // must never quietly drain coins.
        private void OnTriggerEnter2D(Collider2D other) => TryBuy(other);

        private void TryBuy(Collider2D other)
        {
            if (sold) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            var inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null) return;

            if (!inventory.SpendCoins(price))
            {
                if (Time.time >= nextMessageAt)
                {
                    nextMessageAt = Time.time + 2f;
                    GameEvents.RaiseMessage($"{displayName} — {price} coins. Smash pots, slay foes.");
                }
                return;
            }

            switch (itemType)
            {
                case ShopItemType.HeartContainer:
                    var health = player.GetComponent<Health>();
                    if (health != null) health.IncreaseMax(2);
                    break;
                case ShopItemType.SwiftBoots:
                    player.MultiplySpeed(1.15f);
                    break;
                case ShopItemType.Bomb:
                    var inv = player.GetComponent<PlayerInventory>();
                    if (inv != null) inv.AddBombs(1);
                    break;
            }

            Sfx.Play(SfxId.Key);
            GameEvents.RaiseMessage($"Bought {displayName}!");

            if (oneTime)
            {
                sold = true;
                Destroy(gameObject);
            }
            // restockable pedestals: step off and back on to buy another
        }
    }
}
