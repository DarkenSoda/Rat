using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// A lamp that counts for stealth. Put it on a shadow-casting spot or point light; every other light stays decorative.
    /// It answers two questions for <see cref="RatExposure"/>: how strongly it reaches a point (cone, range and intensity,
    /// ignoring blockers), and whether something stands between that point and the lamp.
    /// During a visit <see cref="StealthLighting"/> brightens it; the artist's values are the night look and are restored.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class StealthLight : MonoBehaviour
    {
        [Tooltip("Multiplies how much this lamp counts for stealth. 0 makes it purely visual")]
        [Min(0f)] public float weight = 1f;

        [Header("Visit look")]
        [Tooltip("Intensity multiplier while the kitchen lights are on")]
        [Min(0f)] public float visitIntensityMultiplier = 2.5f;
        [Tooltip("Shadow strength while the kitchen lights are on")]
        [Range(0f, 1f)] public float visitShadowStrength = 1f;

        [Header("Rays")]
        [Tooltip("Rays stop this far short of the bulb, so the lamp's own shade never counts as cover")]
        [Min(0f)] public float rayClearance = 0.3f;

        public Light Light { get; private set; }

        /// <summary>Intensity as the artist set it (the night value). Used for gameplay so the light level is the same at night and during a visit.</summary>
        public float BaseIntensity { get; private set; }
        float _baseShadowStrength;
        bool _captured;

        void Awake() => Capture();

        void Capture()
        {
            if (_captured) return;
            Light = GetComponent<Light>();
            BaseIntensity = Light.intensity;
            _baseShadowStrength = Light.shadowStrength;
            _captured = true;
        }

        void OnDisable()
        {
            if (_captured) Apply(0f); // leave the light as the artist set it
        }

        /// <summary>0 = night (artist values), 1 = kitchen lights fully on.</summary>
        public void Apply(float blend)
        {
            Capture();
            Light.intensity = BaseIntensity * Mathf.Lerp(1f, visitIntensityMultiplier, blend);
            Light.shadowStrength = Mathf.Lerp(_baseShadowStrength, visitShadowStrength, blend);
        }

        /// <summary>
        /// How strongly this lamp reaches <paramref name="point"/> if nothing is in the way, using URP's falloff
        /// (inverse square with a smooth fade at the range, smooth cone edge). 0 when out of range or outside the cone.
        /// </summary>
        public float Reach(Vector3 point)
        {
            Capture();
            if (!isActiveAndEnabled || !Light.enabled || weight <= 0f) return 0f;

            Vector3 toPoint = point - transform.position;
            float sqrDistance = toPoint.sqrMagnitude;
            float range = Light.range;
            if (sqrDistance >= range * range) return 0f;

            // URP distance attenuation: 1/d², faded to 0 at the range.
            float fade = 1f - (sqrDistance * sqrDistance) / (range * range * range * range);
            float attenuation = fade * fade / Mathf.Max(sqrDistance, 0.0001f);

            if (Light.type == LightType.Spot)
            {
                float cosAngle = Vector3.Dot(transform.forward, toPoint.normalized);
                float cosOuter = Mathf.Cos(Light.spotAngle * 0.5f * Mathf.Deg2Rad);
                float cosInner = Mathf.Cos(Light.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                float cone = Mathf.Clamp01((cosAngle - cosOuter) / Mathf.Max(cosInner - cosOuter, 0.0001f));
                if (cone <= 0f) return 0f;
                attenuation *= cone * cone;
            }
            else if (Light.type != LightType.Point)
            {
                return 0f; // only spot and point lamps take part
            }

            return BaseIntensity * weight * attenuation;
        }

        /// <summary>True when something on <paramref name="shieldLayers"/>, other than <paramref name="ignore"/>, is between the point and the lamp.</summary>
        public bool IsBlocked(Vector3 point, LayerMask shieldLayers, Transform ignore, RaycastHit[] buffer)
        {
            Vector3 toLight = transform.position - point;
            float length = toLight.magnitude - rayClearance;
            if (length <= 0f) return false;

            int count = Physics.RaycastNonAlloc(point, toLight / (length + rayClearance), buffer, length, shieldLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // The rat never shields itself. A carried object has its colliders off, so it does not either.
                if (ignore != null && buffer[i].collider.transform.IsChildOf(ignore)) continue;
                return true;
            }
            return false;
        }

        void OnDrawGizmosSelected()
        {
            var l = GetComponent<Light>();
            if (l == null) return;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, rayClearance);
        }
    }
}
