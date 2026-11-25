using UnityEngine;
using UnityEngine.Rendering;

namespace RatGame
{
    /// <summary>
    /// The one angled directional ceiling light. The same light stays on all game: very low at night so the hiding
    /// shadows are faintly visible, strong during a visit. Because it never moves, faint and strong shadows match.
    /// The brightness never decides exposure; <see cref="Homeowner"/> does.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class KitchenLight : MonoBehaviour
    {
        public static KitchenLight Instance { get; private set; }

        [Header("Night: faint shadows")]
        public float nightIntensity = 0.28f;
        public Color nightColor = new Color(0.62f, 0.7f, 1f);
        public Color nightAmbient = new Color(0.25f, 0.26f, 0.34f);

        [Header("Kitchen light on: strong shadows")]
        public float litIntensity = 1.5f;
        public Color litColor = new Color(1f, 0.93f, 0.78f);
        public Color litAmbient = new Color(0.42f, 0.39f, 0.35f);

        [Header("Switch (seconds)")]
        public float switchOnTime = 0.08f;
        public float switchOffTime = 0.3f;

        /// <summary>From any point in the kitchen toward the light.</summary>
        public Vector3 DirectionToLight => -transform.forward;

        Light _light;
        float _blend;

        void Awake()
        {
            Instance = this;
            Apply(0f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            bool on = Homeowner.Instance != null && Homeowner.Instance.LightsOn;
            float time = Mathf.Max(0.01f, on ? switchOnTime : switchOffTime);
            float blend = Mathf.MoveTowards(_blend, on ? 1f : 0f, Time.deltaTime / time);
            if (!Mathf.Approximately(blend, _blend)) Apply(blend);
        }

        /// <summary>0 = night, 1 = kitchen light on.</summary>
        public void Apply(float blend)
        {
            _blend = blend;
            if (_light == null) _light = GetComponent<Light>();
            _light.intensity = Mathf.Lerp(nightIntensity, litIntensity, blend);
            _light.color = Color.Lerp(nightColor, litColor, blend);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, litAmbient, blend);
        }
    }
}
