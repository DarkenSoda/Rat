using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Feeds the rat's Animator with what the other rat systems are doing: carrying, pushing or pulling, climbing,
    /// hanging, pulling up, jumping off and hiding. Locomotion and jumping stay in <see cref="RatController"/>.
    /// The controller is built by Rat / Build Rat Animator.
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatClimb), typeof(RatGrip))]
    public class RatAnimation : MonoBehaviour
    {
        /// <summary>What the base layer shows. Values match the Animator's Mode parameter.</summary>
        public enum Mode { Normal = 0, Heavy = 1, ClimbSurface = 2, Hang = 3, PullUp = 4, Hide = 5 }

        static readonly int ModeId = Animator.StringToHash("Mode");
        static readonly int ModeChangedId = Animator.StringToHash("ModeChanged");
        static readonly int JumpOffId = Animator.StringToHash("JumpOff");
        static readonly int CarryingId = Animator.StringToHash("Carrying");
        static readonly int HeavyDirId = Animator.StringToHash("HeavyDir");
        static readonly int HeavyRateId = Animator.StringToHash("HeavyRate");
        static readonly int ClimbDirId = Animator.StringToHash("ClimbDir");
        static readonly int ClimbRateId = Animator.StringToHash("ClimbRate");
        static readonly int ShimmyId = Animator.StringToHash("Shimmy");

        [Tooltip("Speeds at which the climb and push clips play at their normal rate (units/s)")]
        public float fullRateClimbSpeed = 1.6f;
        public float fullRateHeavySpeed = 1.8f;
        public float paramSmoothing = 12f;
        [Tooltip("How fast the upper-body carry layer fades in and out")]
        public float carryLayerFadeSpeed = 6f;

        [Header("Hand IK")]
        [Tooltip("How fast the hands move onto or off a grip point (weight per second)")]
        public float ikBlendSpeed = 8f;
        [Tooltip("Half the distance between the hands on a pushed object or a wide carried one")]
        public float handSpread = 0.13f;
        [Tooltip("Carried objects up to twice this wide are held by their sides, between the hands")]
        public float sideGripReach = 0.42f;
        [Tooltip("Height of the hands on a pushed object, above the feet")]
        public float pushHandHeight = 0.55f;

        public Mode Current { get; private set; }

        /// <summary>True when the Animator has the rat controller, so the clips replace placeholder effects.</summary>
        public bool Ready => _ready;

        Animator _animator;
        RatController _rat;
        RatClimb _climb;
        RatGrip _grip;
        RatHidePose _hide;
        bool _ready;
        int _carryLayer = -1;
        float _carryWeight;
        float _gripIK, _carryIK;
        Vector3 _leftGrip, _rightGrip;
        RatClimb.Mode _lastClimbMode;
        Vector3 _lastPosition;
        float _heavyDir = 1f, _climbDir = 1f;
        float _heavyRate, _climbRate, _shimmy;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _rat = GetComponent<RatController>();
            _climb = GetComponent<RatClimb>();
            _grip = GetComponent<RatGrip>();
            _hide = GetComponent<RatHidePose>();
            _ready = _animator != null && HasParameter(ModeId);
            if (_ready) _carryLayer = _animator.GetLayerIndex("Carry");
            _lastPosition = transform.position;
        }

        void LateUpdate()
        {
            if (!_ready) return;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 velocity = (transform.position - _lastPosition) / dt;
            _lastPosition = transform.position;

            // Jumping off backwards is the only way a climb ends with an upward launch.
            bool jumpedOff = _lastClimbMode is RatClimb.Mode.Surface or RatClimb.Mode.Edge && !_climb.Active && velocity.y > 0.5f;
            _lastClimbMode = _climb.CurrentMode;

            // ModeChanged stays set until a transition uses it, so a change made during a blend is not lost.
            // A jump-off has its own state, which leads into the fall by itself.
            Mode mode = PickMode();
            if (mode != Current)
            {
                Current = mode;
                _animator.SetInteger(ModeId, (int)mode);
                _animator.SetTrigger(ModeChangedId);
            }
            if (jumpedOff)
            {
                _animator.ResetTrigger(ModeChangedId);
                _animator.SetTrigger(JumpOffId);
            }

            bool carrying = _grip.Held != null;
            _animator.SetBool(CarryingId, carrying);
            UpdateCarryLayer(carrying, dt);

            float t = 1f - Mathf.Exp(-paramSmoothing * dt);
            if (mode == Mode.Heavy)
            {
                float along = Vector3.Dot(velocity, transform.forward);
                if (Mathf.Abs(along) > 0.1f) _heavyDir = Mathf.Sign(along);
                _heavyRate = Mathf.Lerp(_heavyRate, Mathf.Clamp01(Mathf.Abs(along) / fullRateHeavySpeed), t);
                _animator.SetFloat(HeavyDirId, _heavyDir);
                _animator.SetFloat(HeavyRateId, _heavyRate);
            }
            else if (mode == Mode.ClimbSurface)
            {
                float sideways = Vector3.Dot(velocity, transform.right);
                if (Mathf.Abs(velocity.y) > 0.1f) _climbDir = Mathf.Sign(velocity.y);
                float speed = Mathf.Max(Mathf.Abs(velocity.y), Mathf.Abs(sideways));
                _climbRate = Mathf.Lerp(_climbRate, Mathf.Clamp01(speed / fullRateClimbSpeed), t);
                _animator.SetFloat(ClimbDirId, _climbDir);
                _animator.SetFloat(ClimbRateId, _climbRate);
            }
            else if (mode == Mode.Hang)
            {
                float sideways = Vector3.Dot(velocity, transform.right);
                _shimmy = Mathf.Lerp(_shimmy, Mathf.Clamp(sideways / Mathf.Max(0.01f, _climb.shuffleSpeed), -1f, 1f), t);
                _animator.SetFloat(ShimmyId, _shimmy);
            }
        }

        /// <summary>
        /// Puts the hands where the rat holds on: the lip of an edge, the face of a pushed object (base layer), or the
        /// sides of a carried object (carry layer, which overrides the arms). Weights blend so hands never snap.
        /// </summary>
        void OnAnimatorIK(int layerIndex)
        {
            if (!_ready) return;
            float step = ikBlendSpeed * Time.deltaTime;

            if (layerIndex == 0)
            {
                bool gripping = TryEdgeHands(out Vector3 l, out Vector3 r) || TryHeavyHands(out l, out r);
                if (gripping) { _leftGrip = l; _rightGrip = r; }
                _gripIK = Mathf.MoveTowards(_gripIK, gripping ? 1f : 0f, step);
                SetHands(_leftGrip, _rightGrip, _gripIK);
            }
            else if (layerIndex == _carryLayer)
            {
                bool carrying = TryCarryHands(out Vector3 l, out Vector3 r);
                _carryIK = Mathf.MoveTowards(_carryIK, carrying ? 1f : 0f, step);
                if (carrying) SetHands(l, r, _carryIK);
            }
        }

        bool TryEdgeHands(out Vector3 left, out Vector3 right)
        {
            right = default;
            return _climb.TryGetEdgeHandPoint(-1, out left) && _climb.TryGetEdgeHandPoint(1, out right);
        }

        bool TryHeavyHands(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            var heavy = _grip.HeavyGripped;
            var box = heavy != null ? heavy.GetComponent<Collider>() : null;
            if (box == null) return false;
            Vector3 chest = transform.position + Vector3.up * pushHandHeight;
            left = box.ClosestPoint(chest - transform.right * handSpread);
            right = box.ClosestPoint(chest + transform.right * handSpread);
            return true;
        }

        bool TryCarryHands(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            var item = _grip.Held;
            if (item == null) return false;

            // Objects the arms can span are held by their sides, between the hands (towards the near end, within reach);
            // wider ones by the lower part of the near face.
            Transform t = item.transform;
            Vector3 c = item.LocalCenter, h = item.HalfSize;
            Vector3 leftLocal, rightLocal;
            if (h.x <= sideGripReach)
            {
                leftLocal = c + new Vector3(-h.x, 0f, -h.z * 0.5f);
                rightLocal = c + new Vector3(h.x, 0f, -h.z * 0.5f);
            }
            else
            {
                leftLocal = c + new Vector3(-handSpread, -h.y * 0.4f, -h.z);
                rightLocal = c + new Vector3(handSpread, -h.y * 0.4f, -h.z);
            }
            left = t.position + t.rotation * leftLocal;
            right = t.position + t.rotation * rightLocal;
            return true;
        }

        void SetHands(Vector3 left, Vector3 right, float weight)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
            if (weight <= 0f) return;
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, left);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, right);
        }

        /// <summary>
        /// The carry layer overrides the arms, so it is faded out when nothing is carried; an empty state on a
        /// layer at full weight would keep holding the last arm pose.
        /// </summary>
        void UpdateCarryLayer(bool carrying, float dt)
        {
            if (_carryLayer < 0) return;
            bool busy = carrying || _animator.GetCurrentAnimatorStateInfo(_carryLayer).IsName("PutDown")
                                 || _animator.IsInTransition(_carryLayer);
            _carryWeight = Mathf.MoveTowards(_carryWeight, busy ? 1f : 0f, carryLayerFadeSpeed * dt);
            _animator.SetLayerWeight(_carryLayer, _carryWeight);
        }

        Mode PickMode()
        {
            switch (_climb.CurrentMode)
            {
                case RatClimb.Mode.Surface: return Mode.ClimbSurface;
                case RatClimb.Mode.Edge: return Mode.Hang;
                case RatClimb.Mode.PullUp: return Mode.PullUp;
            }
            if (_rat.GrippingHeavy) return Mode.Heavy;
            if (_hide != null && _hide.Hiding) return Mode.Hide;
            return Mode.Normal;
        }

        bool HasParameter(int id)
        {
            if (_animator.runtimeAnimatorController == null) return false;
            foreach (var p in _animator.parameters)
                if (p.nameHash == id) return true;
            return false;
        }
    }
}
