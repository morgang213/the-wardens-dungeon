using UnityEngine;

namespace TopDownRPG.Core
{
    /// Quick expanding flash: scales up and fades out, then removes itself.
    [RequireComponent(typeof(SpriteRenderer))]
    public class ExplosionFx : MonoBehaviour
    {
        [SerializeField] private float lifetime = 0.3f;
        [SerializeField] private float startScale = 0.7f;
        [SerializeField] private float endScale = 2.8f;

        private SpriteRenderer spriteRenderer;
        private float bornAt;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            bornAt = Time.time;
        }

        private void Update()
        {
            float f = (Time.time - bornAt) / lifetime;
            if (f >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, f);
            var color = spriteRenderer.color;
            color.a = 1f - f;
            spriteRenderer.color = color;
        }
    }
}
