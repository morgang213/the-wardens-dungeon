using UnityEngine;

namespace TopDownRPG.Combat
{
    /// Sweeps the slash hitbox through an arc around its owner instead of leaving it
    /// static — looks like a swing, and the moving collider hits a wider area.
    [RequireComponent(typeof(SpriteRenderer))]
    public class SwingArc : MonoBehaviour
    {
        [SerializeField] private float arcDegrees = 110f;
        [SerializeField] private float duration = 0.15f;

        private Vector3 pivot;
        private float baseAngle;
        private float radius;
        private float startedAt;
        private bool configured;
        private SpriteRenderer spriteRenderer;

        private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        public void Configure(Vector3 pivotPoint, float facingAngleDegrees)
        {
            pivot = pivotPoint;
            baseAngle = facingAngleDegrees;
            radius = Vector3.Distance(transform.position, pivot);
            startedAt = Time.time;
            configured = true;
            Apply(0f);
        }

        private void Update()
        {
            if (!configured) return;
            Apply(Mathf.Clamp01((Time.time - startedAt) / duration));
        }

        private void Apply(float f)
        {
            float angle = baseAngle - arcDegrees * 0.5f + arcDegrees * f;
            float rad = angle * Mathf.Deg2Rad;
            transform.position = pivot + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            var color = spriteRenderer.color;
            color.a = 1f - f * 0.7f; // trail off toward the end of the swing
            spriteRenderer.color = color;
        }
    }
}
