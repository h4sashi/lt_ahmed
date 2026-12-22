using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LtAhmed.Missions
{
    // Slides the sun's cloud-shadow cookie across the ground. Drawing only.
    [RequireComponent(typeof(Light), typeof(UniversalAdditionalLightData))]
    public sealed class CloudShadowDrift : MonoBehaviour
    {
        [Tooltip("Metres per second, in the light's own plane.")]
        public Vector2 wind = new Vector2(1.5f, .7f);
        UniversalAdditionalLightData data;
        Vector2 start;
        void Awake() { data = GetComponent<UniversalAdditionalLightData>(); start = data.lightCookieOffset; }
        void Update()
        {
            var size = data.lightCookieSize;
            data.lightCookieOffset = new Vector2(Mathf.Repeat(start.x + wind.x * Time.time, size.x), Mathf.Repeat(start.y + wind.y * Time.time, size.y));
        }
    }
}
