using UnityEngine;

namespace TopDownRPG.Dungeon
{
    /// A heavy stone block the player shoves around (Zelda-style). Pure physics push
    /// with damping and a speed cap for a chunky feel. Wired by the editor bootstrap.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PushBlock : MonoBehaviour
    {
        [SerializeField] private float maxSpeed = 2f;

        private Rigidbody2D body;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.linearDamping = 10f;
            body.freezeRotation = true;
            body.gravityScale = 0f;
        }

        private void FixedUpdate() =>
            body.linearVelocity = Vector2.ClampMagnitude(body.linearVelocity, maxSpeed);
    }
}
