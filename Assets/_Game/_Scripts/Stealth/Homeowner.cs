using System;
using UnityEngine;

namespace RatGame
{
    public enum VisitPhase { Asleep, Warning, LightsOn, Leaving }

    /// <summary>
    /// Runs one homeowner visit at a time: warning, lights on, leaving. Noise is accepted only while asleep.
    /// The homeowner is never seen; the kitchen light, the wall shadow, exposure and audio react to the phase.
    /// When the run ends the visit stops where it is, so the light does not change during the lose sequence.
    /// </summary>
    public class Homeowner : MonoBehaviour
    {
        public static Homeowner Instance { get; private set; }

        [Header("Phase lengths in seconds (GAME_DESIGN section 17)")]
        public float warningTime = 4f;
        public float lightsOnTime = 3f;
        public float leavingTime = 2f;

        public VisitPhase Phase { get; private set; } = VisitPhase.Asleep;
        public bool Visiting => Phase != VisitPhase.Asleep;
        public bool LightsOn => Phase == VisitPhase.LightsOn;

        /// <summary>0 at the start of the current phase, 1 at its end. Always 0 while asleep.</summary>
        public float PhaseProgress => Visiting ? Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, PhaseLength)) : 0f;

        public event Action<VisitPhase> PhaseChanged;

        float _elapsed;
        NoiseSystem _noise;

        float PhaseLength => Phase switch
        {
            VisitPhase.Warning => warningTime,
            VisitPhase.LightsOn => lightsOnTime,
            VisitPhase.Leaving => leavingTime,
            _ => 0f
        };

        static bool RunIsPlaying => GameRun.Instance == null || GameRun.Instance.IsPlaying;

        void Awake() => Instance = this;

        void Start()
        {
            _noise = NoiseSystem.Instance;
            if (_noise != null) _noise.LoudImpact += OnLoudImpact;
            else Debug.LogError("Homeowner: there is no NoiseSystem in the scene", this);
        }

        void OnDestroy()
        {
            if (_noise != null) _noise.LoudImpact -= OnLoudImpact;
            if (Instance == this) Instance = null;
        }

        void OnLoudImpact(NoiseMaker source, float speed)
        {
            if (Visiting || !RunIsPlaying) return; // new noise during a visit is ignored
            SetPhase(VisitPhase.Warning);
        }

        void Update()
        {
            if (!Visiting || !RunIsPlaying) return;

            _elapsed += Time.deltaTime;
            if (_elapsed < PhaseLength) return;

            SetPhase(Phase switch
            {
                VisitPhase.Warning => VisitPhase.LightsOn,
                VisitPhase.LightsOn => VisitPhase.Leaving,
                _ => VisitPhase.Asleep
            });
        }

        void SetPhase(VisitPhase phase)
        {
            Phase = phase;
            _elapsed = 0f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
