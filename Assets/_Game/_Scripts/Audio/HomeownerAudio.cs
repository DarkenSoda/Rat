using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The homeowner is never seen, so their footsteps are the main warning (GAME_DESIGN section 11): they approach
    /// during the warning phase (getting louder), and walk away while leaving (getting quieter). Each step lands when
    /// the wall shadow's walk bob touches down, so picture and sound agree. Light switch clicks mark the lights phase.
    /// The music ducks for the whole visit so the steps cut through.
    /// </summary>
    public class HomeownerAudio : MonoBehaviour
    {
        [Tooltip("Steps while far away (the wooden hallway)")]
        public SfxCue footstepFar;
        [Tooltip("Steps once close (the kitchen's hard floor)")]
        public SfxCue footstepNear;
        [Tooltip("Step loudness from which the near (kitchen floor) steps play")]
        [Range(0f, 1f)] public float nearFrom = 0.7f;
        public SfxCue switchOn;
        public SfxCue switchOff;
        [Tooltip("Optional: steps come from the wall shadow; otherwise from the listener")]
        public HomeownerShadow shadow;
        [Tooltip("Step loudness at the start of the warning and at the end of leaving (far away)")]
        [Range(0f, 1f)] public float farVolume = 0.35f;
        [Tooltip("Music level during a visit (1 = no duck)")]
        [Range(0f, 1f)] public float musicDuck = 0.35f;

        Homeowner _owner;
        int _lastStep = -1;

        void Start()
        {
            _owner = Homeowner.Instance;
            if (_owner != null) _owner.PhaseChanged += OnPhase;
            if (shadow == null) shadow = FindFirstObjectByType<HomeownerShadow>();
        }

        void OnDestroy()
        {
            if (_owner != null) _owner.PhaseChanged -= OnPhase;
        }

        void OnPhase(VisitPhase phase)
        {
            var audio = AudioManager.Instance;
            if (audio == null) return;
            switch (phase)
            {
                case VisitPhase.Warning:
                    audio.Duck(musicDuck, 0.8f);
                    break;
                case VisitPhase.LightsOn:
                    audio.PlayAt(switchOn, StepPosition());
                    break;
                case VisitPhase.Leaving:
                    audio.PlayAt(switchOff, StepPosition());
                    break;
                case VisitPhase.Asleep:
                    audio.Duck(1f, 2f);
                    break;
            }
        }

        void Update()
        {
            if (_owner == null) return;
            bool walking = _owner.Phase == VisitPhase.Warning || _owner.Phase == VisitPhase.Leaving;
            if (!walking || (GameRun.Instance != null && !GameRun.Instance.IsPlaying))
            {
                _lastStep = -1;
                return;
            }

            // Same clock as HomeownerShadow's bob: |sin(t * pi * rate)| touches 0 once per step.
            float rate = shadow != null ? shadow.stepRate : 1.6f;
            int step = Mathf.FloorToInt(Time.time * rate);
            if (step == _lastStep) return;
            bool first = _lastStep < 0;
            _lastStep = step;
            if (first) return; // wait for the first real foot-down

            float t = _owner.PhaseProgress;
            float level = _owner.Phase == VisitPhase.Warning ? Mathf.Lerp(farVolume, 1f, t) : Mathf.Lerp(1f, farVolume * 0.7f, t);
            AudioManager.Instance?.PlayAt(level >= nearFrom ? footstepNear : footstepFar, StepPosition(), level);
        }

        Vector3 StepPosition()
        {
            if (shadow != null) return new Vector3(shadow.transform.position.x, 0f, shadow.transform.position.z);
            var cam = Camera.main;
            return cam != null ? cam.transform.position : Vector3.zero;
        }
    }
}
