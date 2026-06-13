using UnityEngine;

namespace TopDownRPG.Enemies
{
    /// Basic melee chaser: walk at the player, hit on contact range.
    public class EnemyAI : EnemyBase
    {
        protected override void Behave(float distanceToTarget)
        {
            if (distanceToTarget <= stats.attackRange)
            {
                Stop();
                TryMeleeAttack();
            }
            else if (distanceToTarget <= stats.aggroRadius)
            {
                MoveTowards(target.position, stats.moveSpeed);
            }
            else
            {
                Stop();
            }
        }
    }
}
