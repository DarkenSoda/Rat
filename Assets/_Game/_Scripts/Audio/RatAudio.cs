using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// The rat's own sounds (GAME_DESIGN section 15, "character feel only, never wakes the homeowner", A-7): footsteps,
    /// jump and land, picking things up and putting them down, gripping and dragging heavy objects, climbing, the hiding
    /// pose and the odd squeak. It only watches the rat's public state (grounded, held, gripped, climb mode, hiding), so
    /// none of the movement code knows about audio. Footsteps follow the walk clip's events; if a walk ever plays
    /// without them, steps fall back to distance travelled.
    /// </summary>
    [RequireComponent(typeof(RatController))]
    public class RatAudio : MonoBehaviour
    {
        public SfxCue step;
        public SfxCue jump;
        public SfxCue land;
        public SfxCue squeak;
        public SfxCue pickUp;
        public SfxCue putDown;
        public SfxCue grab;
        public SfxCue dragLoop;
        public SfxCue climb;
        public SfxCue hide;

        [Tooltip("Chance of a squeak with a jump, a cheese pick-up or a heavy grab")]
        [Range(0f, 1f)] public float squeakChance = 0.35f;
        [Tooltip("Distance per footstep when the walk clip sends no events")]
        public float stepDistance = 0.45f;
        [Tooltip("Seconds between scratches while climbing")]
        public float climbScratchInterval = 0.38f;
        [Tooltip("Shorter time in the air than this lands silently (stairs, small bumps)")]
        public float minAirTime = 0.18f;

        RatController _controller;
        RatGrip _grip;
        RatClimb _climb;
        RatHidePose _hide;

        bool _wasGrounded = true, _wasClimbing, _wasHiding, _wasHeavyReady;
        float _airTime, _lastEventStep = -10f, _stepTravel, _nextScratch;
        float _pickT = 1f, _putT = 1f;
        Carryable _held;
        Vector3 _lastPosition;
        RatClimb.Mode _climbMode;
        AudioSource _drag;

        void Awake()
        {
            _controller = GetComponent<RatController>();
            _grip = GetComponent<RatGrip>();
            _climb = GetComponent<RatClimb>();
            _hide = GetComponent<RatHidePose>();
            _controller.Footstep += OnFootstepEvent;
            _lastPosition = transform.position;
        }

        void OnDestroy()
        {
            if (_controller != null) _controller.Footstep -= OnFootstepEvent;
            StopDrag();
        }

        AudioManager Audio => AudioManager.Instance;

        void OnFootstepEvent()
        {
            _lastEventStep = Time.time;
            if (_controller.Grounded && !_controller.GrippingHeavy) Play(step);
        }

        void Update()
        {
            if (Audio == null) return;
            Vector3 position = transform.position;
            Vector3 delta = position - _lastPosition;
            float verticalSpeed = Time.deltaTime > 0f ? delta.y / Time.deltaTime : 0f;
            _lastPosition = position;

            bool climbing = _climb != null && _climb.Active;
            bool grounded = _controller.Grounded && !climbing;

            // ---- jump and land -------------------------------------------------------------------------------
            if (!grounded && !climbing) _airTime += Time.deltaTime;
            if (_wasGrounded && !grounded && !climbing && verticalSpeed > 1.5f * _controller.Size) { Play(jump); MaybeSqueak(1.1f); }
            if (_wasClimbing && !climbing && _climbMode != RatClimb.Mode.PullUp && verticalSpeed > 1f) Play(jump); // jump off a wall
            if (!_wasGrounded && grounded && _airTime >= minAirTime) Play(land, Mathf.Clamp01(0.6f + _airTime));
            if (grounded || climbing) _airTime = 0f;

            // ---- footsteps fallback --------------------------------------------------------------------------
            if (grounded && !_controller.GrippingHeavy && Time.time - _lastEventStep > 0.6f)
            {
                _stepTravel += new Vector2(delta.x, delta.z).magnitude;
                if (_stepTravel >= stepDistance * _controller.Size) { _stepTravel = 0f; Play(step); }
            }
            else _stepTravel = 0f;

            UpdateCarry();
            UpdateHeavy();
            UpdateClimb(climbing);

            // ---- hiding pose -------------------------------------------------------------------------------
            bool hiding = _hide != null && _hide.Hiding;
            if (hiding && !_wasHiding) Play(hide);
            _wasHiding = hiding;

            _wasGrounded = grounded;
            _wasClimbing = climbing;
        }

        /// <summary>Sounds at the moment the hands touch the object (the grip's own contact points), not on the click.</summary>
        void UpdateCarry()
        {
            if (_grip == null) return;
            var held = _grip.Held;
            if (held != _held && held != null) _pickT = 0f; // a new pick-up started
            float pick = _grip.PickUpProgress;
            if (held != null && _pickT < _grip.pickUpContact && pick >= _grip.pickUpContact)
            {
                Play(pickUp);
                if (held is Cheese) MaybeSqueak(1.2f, 1f); // always pleased about cheese
            }
            _pickT = held != null ? pick : 1f;

            float put = _grip.PutDownProgress;
            if (_putT < _grip.putDownContact && put >= _grip.putDownContact) Play(putDown);
            _putT = put;
            _held = held;
        }

        void UpdateHeavy()
        {
            if (_grip == null) return;
            bool ready = _grip.HeavyReady;
            if (ready && !_wasHeavyReady) { Play(grab); MaybeSqueak(0.9f); }
            _wasHeavyReady = ready;

            bool dragging = ready && Mathf.Abs(_controller.HeavyIntent) > 0f;
            if (dragging && _drag == null && dragLoop != null)
                _drag = Audio.PlayOn(dragLoop, transform, _controller.HeavyIntent < 0f ? 0.7f : 1f);
            else if (!dragging) StopDrag();
        }

        void UpdateClimb(bool climbing)
        {
            if (_climb == null) return;
            var mode = _climb.CurrentMode;
            if (mode != _climbMode)
            {
                if (mode == RatClimb.Mode.Surface || mode == RatClimb.Mode.Edge) Play(climb);   // catching the wall or ledge
                if (mode == RatClimb.Mode.PullUp) { Play(grab, 0.8f); _nextScratch = Time.time + 0.5f; } // effort
                _climbMode = mode;
            }
            bool moving = climbing && _climb.ClimbIntent.sqrMagnitude > 0.01f;
            if ((moving || mode == RatClimb.Mode.PullUp) && Time.time >= _nextScratch)
            {
                _nextScratch = Time.time + climbScratchInterval * (mode == RatClimb.Mode.PullUp ? 2.2f : 1f);
                Play(climb, 0.7f);
            }
        }

        void MaybeSqueak(float pitch, float chance = -1f)
        {
            if (Random.value < (chance < 0f ? squeakChance : chance)) Audio.PlayAt(squeak, transform.position, 1f, pitch);
        }

        void Play(SfxCue cue, float volume = 1f) => Audio?.PlayAt(cue, transform.position, volume);

        void StopDrag()
        {
            if (_drag != null && Audio != null) Audio.Stop(_drag, dragLoop);
            _drag = null;
        }
    }
}
