using System.Collections;
using TopDownRPG.Combat;
using TopDownRPG.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TopDownRPG.Player
{
    /// Spin, shrink, and fade out on death (with a sting) instead of a gray freeze.
    /// GameManager reloads the scene ~2s later, so the whole sequence fits inside.
    [RequireComponent(typeof(Health))]
    public class PlayerDeathSequence : MonoBehaviour
    {
        [SerializeField] private float duration = 1.2f;

        private Health health;
        private SpriteRenderer spriteRenderer;
        private Light2D glow;

        private void Awake()
        {
            health = GetComponent<Health>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            glow = GetComponent<Light2D>();
        }

        private void Start() => health.Died += OnDied;

        private void OnDied()
        {
            Sfx.Play(SfxId.PlayerDeath);
            CameraShake.Shake(0.4f, 0.5f);

            // freeze the walk animation and stop physical interactions with the body
            var animator = GetComponent<CharacterSpriteAnimator>();
            if (animator != null) animator.enabled = false;
            var collider = GetComponent<Collider2D>();
            if (collider != null) collider.enabled = false;

            StartCoroutine(SpinOut());
        }

        private IEnumerator SpinOut()
        {
            float startGlow = glow != null ? glow.intensity : 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float f = t / duration;
                transform.rotation = Quaternion.Euler(0f, 0f, 720f * f);
                transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, f);
                if (spriteRenderer != null)
                {
                    var color = spriteRenderer.color;
                    color.a = 1f - f;
                    spriteRenderer.color = color;
                }
                if (glow != null) glow.intensity = startGlow * (1f - f);
                yield return null;
            }
            if (spriteRenderer != null) spriteRenderer.enabled = false;
        }
    }
}
