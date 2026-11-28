using System;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Decides when an impact is loud enough to be noise. Every <see cref="NoiseMaker"/> reports here, so the threshold
    /// is tuned in one place. The rat itself is never a NoiseMaker (A-7) and neither is cheese.
    /// </summary>
    public class NoiseSystem : MonoBehaviour
    {
        public static NoiseSystem Instance { get; private set; }

        [Tooltip("Impacts at or above this speed (units/s) are loud. 4.5 is a free fall of about 1 unit, one rat height.")]
        public float loudImpactSpeed = 4.5f;

        [Tooltip("Impacts this soon after the scene starts are ignored, so props settling into place never wake anyone")]
        public float startGrace = 1f;

        /// <summary>A loud impact happened: who made it and how hard it hit.</summary>
        public event Action<NoiseMaker, float> LoudImpact;

        /// <summary>Any impact after the start grace, loud or not (impact sounds). Fires before LoudImpact.</summary>
        public event Action<NoiseMaker, float> Impact;

        public float LastImpactSpeed { get; private set; }
        public string LastImpactName { get; private set; } = "-";

        float _ignoreUntil;

        void Awake()
        {
            Instance = this;
            _ignoreUntil = Time.time + startGrace;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Report(NoiseMaker source, float impactSpeed)
        {
            if (Time.time < _ignoreUntil) return;

            LastImpactSpeed = impactSpeed;
            LastImpactName = source.name;
            Impact?.Invoke(source, impactSpeed);
            if (impactSpeed >= loudImpactSpeed) LoudImpact?.Invoke(source, impactSpeed);
        }
    }
}
