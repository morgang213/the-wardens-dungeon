using TopDownRPG.Core;
using TopDownRPG.Items;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// One-shot floor plate: step on it, get a burst of coins. Placed among the
    /// hallway spikes as a risk/reward nibble. Wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class PressurePlate : MonoBehaviour
    {
        public Sprite upSprite;
        public Sprite downSprite;
        public GameObject coinPrefab;
        public int coinCount = 4;

        private bool pressed;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (pressed) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            pressed = true;
            GetComponent<SpriteRenderer>().sprite = downSprite;
            Sfx.Play(SfxId.Locked, 0.6f); // dull stone click
            GameEvents.RaiseMessage("Click — the plate gives way!");

            for (int i = 0; i < coinCount; i++)
            {
                var coin = Instantiate(coinPrefab,
                    transform.position + (Vector3)(Random.insideUnitCircle * 0.3f), Quaternion.identity);
                var pickup = coin.GetComponent<Pickup>();
                if (pickup != null) pickup.Hop();
            }
        }
    }
}
