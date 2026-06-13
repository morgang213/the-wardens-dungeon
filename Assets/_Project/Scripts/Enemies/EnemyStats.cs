using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// Tunables for one enemy type. New enemies are data assets, not new code.
    /// Each AI behavior reads the fields it cares about and ignores the rest.
    [CreateAssetMenu(menuName = "TopDownRPG/Enemy Stats", fileName = "EnemyStats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("General")]
        public float moveSpeed = 3f;
        public int maxHealth = 3;
        public float aggroRadius = 6f;

        [Header("Melee / contact")]
        public int contactDamage = 1;
        public float attackRange = 1.2f;
        public float attackCooldown = 1f;
        public float knockbackForce = 5f;

        [Header("Ranged (archers, boss volleys)")]
        public float projectileSpeed = 8f;
        public float minDistance = 0f; // ranged enemies back away when player is closer than this

        [Header("Charge (chargers, boss)")]
        public float chargeRange = 4f;
        public float windupTime = 0.5f;
        public float chargeSpeed = 11f;
        public float chargeDuration = 0.45f;
        public float recoverTime = 0.7f;
    }
}
