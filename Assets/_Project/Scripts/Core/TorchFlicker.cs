using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TopDownRPG.Core
{
    /// Perlin-noise intensity wobble for torch lights.
    [RequireComponent(typeof(Light2D))]
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float flickerAmount = 0.25f;
        [SerializeField] private float flickerSpeed = 9f;

        private Light2D light2d;
        private float baseIntensity;
        private float seed;

        private void Awake()
        {
            light2d = GetComponent<Light2D>();
            baseIntensity = light2d.intensity;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
            light2d.intensity = baseIntensity * (1f + (noise - 0.5f) * 2f * flickerAmount);
        }
    }
}
