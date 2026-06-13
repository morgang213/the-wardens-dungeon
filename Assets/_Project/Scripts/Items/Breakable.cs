using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Items
{
    /// A pot/crate: player attacks break it for a chance at a drop.
    /// Public fields are wired by the editor bootstrap.
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class Breakable : MonoBehaviour
    {
        public GameObject coinDropPrefab;
        [Range(0f, 1f)] public float coinChance = 0.45f;
        public GameObject heartDropPrefab;
        [Range(0f, 1f)] public float heartChance = 0.15f;
        public GameObject breakFxPrefab;

        private bool broken;

        public void Break()
        {
            if (broken) return; // a sword swing can trigger multiple contacts
            broken = true;

            Sfx.Play(SfxId.PotBreak);
            if (breakFxPrefab != null)
                Instantiate(breakFxPrefab, transform.position, Quaternion.identity);

            float roll = Random.value;
            GameObject drop = null;
            if (heartDropPrefab != null && roll < heartChance)
                drop = Instantiate(heartDropPrefab, transform.position, Quaternion.identity);
            else if (coinDropPrefab != null && roll < heartChance + coinChance)
                drop = Instantiate(coinDropPrefab, transform.position, Quaternion.identity);
            if (drop != null)
            {
                var pickup = drop.GetComponent<Pickup>();
                if (pickup != null) pickup.Hop();
            }

            Destroy(gameObject);
        }
    }
}
