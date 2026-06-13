using UnityEngine;

namespace TopDownRPG.Combat
{
    public struct DamageInfo
    {
        public int Amount;
        public Vector2 SourcePosition;
        public float KnockbackForce;

        public DamageInfo(int amount, Vector2 sourcePosition, float knockbackForce = 0f)
        {
            Amount = amount;
            SourcePosition = sourcePosition;
            KnockbackForce = knockbackForce;
        }
    }

    public interface IDamageable
    {
        void TakeDamage(DamageInfo info);
    }
}
