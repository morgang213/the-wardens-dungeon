using TopDownRPG.Combat;
using TopDownRPG.Core;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Items
{
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private GameObject collectFxPrefab;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 3f;

        private Vector3 basePosition;
        private Vector3 hopFrom, hopTo;
        private float hopStartedAt;
        private bool hopping;

        private const float HopDuration = 0.35f;
        private const float HopHeight = 0.4f;

        private Transform playerTransform;
        private Health playerHealth;

        private const float MagnetRadius = 2.2f;
        private const float MagnetSpeed = 7f;

        private void Start()
        {
            basePosition = transform.position;
            if (item == null) Debug.LogError($"{name}: ItemDefinition not assigned — pickup is inert.", this);

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                playerTransform = player.transform;
                playerHealth = player.GetComponent<Health>();
            }
        }

        private bool ShouldMagnetize()
        {
            if (playerTransform == null || playerHealth == null || playerHealth.IsDead) return false;
            // hearts the player can't use shouldn't chase them around
            if (item != null && item.type == ItemType.Heal && playerHealth.Current >= playerHealth.Max) return false;
            return Vector2.Distance(transform.position, playerTransform.position) < MagnetRadius;
        }

        /// Drops bounce out of pots/enemies instead of appearing in place.
        public void Hop()
        {
            hopFrom = transform.position;
            hopTo = hopFrom + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.35f, 0.7f));
            hopStartedAt = Time.time;
            hopping = true;
        }

        private void Update()
        {
            if (hopping)
            {
                float f = (Time.time - hopStartedAt) / HopDuration;
                if (f >= 1f)
                {
                    hopping = false;
                    basePosition = hopTo;
                }
                else
                {
                    transform.position = Vector3.Lerp(hopFrom, hopTo, f)
                                         + Vector3.up * (Mathf.Sin(f * Mathf.PI) * HopHeight);
                    return;
                }
            }

            if (ShouldMagnetize())
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, playerTransform.position, MagnetSpeed * Time.deltaTime);
                basePosition = transform.position; // bob resumes from wherever the magnet left us
                return;
            }

            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (item == null) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            switch (item.type)
            {
                case ItemType.Heal:
                    var health = player.GetComponent<Health>();
                    if (health == null || health.Current >= health.Max) return; // don't waste hearts
                    health.Heal(item.amount);
                    Sfx.Play(SfxId.Heart);
                    break;
                case ItemType.Coin:
                    var inventory = player.GetComponent<PlayerInventory>();
                    if (inventory != null) inventory.AddCoins(item.amount);
                    Sfx.Play(SfxId.Coin);
                    break;
                case ItemType.BossKey:
                    var keyInventory = player.GetComponent<PlayerInventory>();
                    if (keyInventory != null) keyInventory.CollectBossKey();
                    GameEvents.RaiseMessage("You got the Boss Key! The Warden awaits.");
                    Sfx.Play(SfxId.Key);
                    break;
            }

            if (collectFxPrefab != null)
                Instantiate(collectFxPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
