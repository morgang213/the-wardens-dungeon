using TopDownRPG.Core;
using TopDownRPG.Items;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// Activates when the push block is shoved onto it: one-time coin payout.
    /// Wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class FloorSwitch : MonoBehaviour
    {
        public Sprite idleSprite;
        public Sprite pressedSprite;
        public GameObject coinPrefab;
        public int coinCount = 5;

        private bool activated;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (activated) return;
            if (other.GetComponentInParent<PushBlock>() == null) return;

            activated = true;
            GetComponent<SpriteRenderer>().sprite = pressedSprite;
            Sfx.Play(SfxId.Key);
            GameEvents.RaiseMessage("The old mechanism grinds — and pays out!");

            for (int i = 0; i < coinCount; i++)
            {
                var coin = Instantiate(coinPrefab,
                    transform.position + (Vector3)(Random.insideUnitCircle * 0.4f), Quaternion.identity);
                var pickup = coin.GetComponent<Pickup>();
                if (pickup != null) pickup.Hop();
            }
        }
    }
}
