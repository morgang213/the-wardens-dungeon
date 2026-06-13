using UnityEngine;

namespace TopDownRPG.Core
{
    /// Adds a decaying random offset to the camera AFTER Cinemachine has positioned
    /// it (high execution order). The brain rewrites the position every frame, so the
    /// offset never accumulates.
    [DefaultExecutionOrder(1000)]
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake instance;

        private float amplitude;
        private float duration = 1f;
        private float endsAt;

        private void Awake() => instance = this;

        public static void Shake(float strength, float seconds)
        {
            if (instance == null) return;
            instance.amplitude = Mathf.Max(instance.amplitude, strength);
            instance.duration = seconds;
            instance.endsAt = Mathf.Max(instance.endsAt, Time.time + seconds);
        }

        private void LateUpdate()
        {
            if (Time.time >= endsAt || Time.timeScale <= 0f)
            {
                amplitude = 0f;
                return;
            }
            float falloff = (endsAt - Time.time) / duration;
            transform.position += (Vector3)(Random.insideUnitCircle * amplitude * falloff);
        }
    }
}
