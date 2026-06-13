using TopDownRPG.Core;
using TopDownRPG.Player;
using UnityEngine;

namespace TopDownRPG.Items
{
    public enum GearType { MasterSword, GoldenBow }

    /// Free permanent upgrade on a pedestal (bonus-area loot).
    [RequireComponent(typeof(Collider2D))]
    public class GearPickup : MonoBehaviour
    {
        public GearType gearType = GearType.MasterSword;
        public string displayName = "Master Sword";

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            switch (gearType)
            {
                case GearType.MasterSword:
                    var combat = player.GetComponent<PlayerCombat>();
                    if (combat != null) combat.UpgradeSword();
                    break;
                case GearType.GoldenBow:
                    var ranged = player.GetComponent<PlayerRangedAttack>();
                    if (ranged != null) ranged.UpgradeBow();
                    break;
            }

            Sfx.Play(SfxId.Key);
            GameEvents.RaiseMessage($"You found the {displayName}!");
            Destroy(gameObject);
        }
    }
}
