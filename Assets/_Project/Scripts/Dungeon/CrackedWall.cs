using TopDownRPG.Core;
using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// A suspicious wall section. Only a bomb blast removes it.
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public class CrackedWall : MonoBehaviour
    {
        public void Shatter()
        {
            Sfx.Play(SfxId.PotBreak);
            GameEvents.RaiseMessage("The cracked wall crumbles away!");
            Destroy(gameObject);
        }
    }
}
