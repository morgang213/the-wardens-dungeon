using UnityEngine;

namespace TopDownRPG.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Knockback : MonoBehaviour
    {
        [SerializeField] private float recoveryTime = 0.18f;

        /// Movement controllers should not write velocity while this is true.
        public bool IsActive => Time.time < activeUntil;

        private Rigidbody2D body;
        private float activeUntil;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        public void PushAwayFrom(Vector2 source, float force)
        {
            Vector2 direction = ((Vector2)transform.position - source).normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
            body.linearVelocity = Vector2.zero;
            body.AddForce(direction * force, ForceMode2D.Impulse);
            activeUntil = Time.time + recoveryTime;
        }
    }
}
