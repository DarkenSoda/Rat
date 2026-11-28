using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RatGame
{
    /// <summary>
    /// Holds the scene's <see cref="StealthLight"/> lamps and drives the visit look: while the kitchen lights are on the
    /// lamps brighten, their shadows go to full strength, and the ambient light and fill lights dim so the shadows read
    /// clearly. At night everything is exactly as the artist set it. When this is in the scene, <see cref="RatExposure"/>
    /// uses these lamps instead of the single <see cref="KitchenLight"/>.
    /// </summary>
    public class StealthLighting : MonoBehaviour
    {
        public static StealthLighting Instance { get; private set; }

        [Tooltip("The lamps that count for stealth. Fill with the Find Stealth Lights context menu, or Rat / Stealth / Set Up Stealth Lights")]
        public List<StealthLight> lights = new();

        [Header("Visit look")]
        [Tooltip("Ambient light multiplier while the kitchen lights are on. Lower means darker shadows")]
        [Range(0f, 1f)] public float visitAmbient = 0.35f;
        [Tooltip("Decorative lights that dim during a visit (moonlight, fills). They never count for stealth")]
        public List<Light> fillLights = new();
        [Range(0f, 1f)] public float visitFillIntensity = 0.3f;

        [Header("Switch (seconds)")]
        public float switchOnTime = 0.08f;
        public float switchOffTime = 0.3f;

        float _blend;
        SphericalHarmonicsL2 _nightAmbient;
        float[] _fillNight;
        bool _captured;

        void Awake()
        {
            Instance = this;
            lights.RemoveAll(l => l == null);
            fillLights.RemoveAll(l => l == null);
            _nightAmbient = RenderSettings.ambientProbe;
            _fillNight = new float[fillLights.Count];
            for (int i = 0; i < fillLights.Count; i++) _fillNight[i] = fillLights[i].intensity;
            _captured = true;
        }

        void OnDestroy()
        {
            if (_captured) Apply(0f);
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            bool on = Homeowner.Instance != null && Homeowner.Instance.LightsOn;
            float time = Mathf.Max(0.01f, on ? switchOnTime : switchOffTime);
            float blend = Mathf.MoveTowards(_blend, on ? 1f : 0f, Time.deltaTime / time);
            if (!Mathf.Approximately(blend, _blend)) Apply(blend);
        }

        /// <summary>0 = night (artist values), 1 = kitchen lights on.</summary>
        public void Apply(float blend)
        {
            _blend = blend;
            foreach (var l in lights) if (l != null) l.Apply(blend);
            if (!_captured) return;

            RenderSettings.ambientProbe = _nightAmbient * Mathf.Lerp(1f, visitAmbient, blend);
            for (int i = 0; i < fillLights.Count; i++)
                if (fillLights[i] != null) fillLights[i].intensity = _fillNight[i] * Mathf.Lerp(1f, visitFillIntensity, blend);
        }

        [ContextMenu("Find Stealth Lights")]
        public void FindStealthLights()
        {
            lights.Clear();
            lights.AddRange(FindObjectsByType<StealthLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID));
        }
    }
}
