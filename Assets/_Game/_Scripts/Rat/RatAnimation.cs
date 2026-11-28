using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Feeds the rat's Animator with what the other rat systems are doing: carrying, pushing or pulling, climbing,
    /// hanging, pulling up, jumping off and hiding. Locomotion and jumping stay in <see cref="RatController"/>.
    /// The controller is built by Rat / Build Rat Animator.
    ///
    /// Also puts hands and feet on what they touch (IK): hands on the lip of an edge, on a climbed face, on a pushed object
    /// or on a carried one; feet on a climbed face, on a wall under a lip, and on the ground.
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
        static readonly int HangRateId = Animator.StringToHash("HangRate");
        static readonly int PullUpTimeId = Animator.StringToHash("PullUpTime");
        static readonly int HangCatchTimeId = Animator.StringToHash("HangCatchTime");
        static readonly int GrabTimeId = Animator.StringToHash("GrabTime");
        static readonly int PickUpTimeId = Animator.StringToHash("PickUpTime");
        static readonly int PutDownTimeId = Animator.StringToHash("PutDownTime");

        [Tooltip("How quickly the playback rates follow the rat's speed")]
        public float paramSmoothing = 12f;
        [Tooltip("Playback rate is never above this, whatever the speed")]
        public float maxRate = 20f;
        [Tooltip("How fast the upper-body carry layer fades in and out")]
        public float carryLayerFadeSpeed = 6f;

        [Header("Standing up after a pull-up")]
        [Tooltip("Share of the pull-up after which the feet are held on the top. The clip ends with the body a little " +
                 "high, so without this the rat stands on air until it blends back to standing")]
        [Range(0f, 1f)] public float pullUpFeetDown = 0.8f;
        [Tooltip("Seconds the feet take to stop being held down once the rat is standing again")]
        public float feetDownFadeTime = 0.15f;

        [Header("Hand IK")]
        [Tooltip("How fast hands and feet move onto or off what they hold or stand on (weight per second)")]
        public float ikBlendSpeed = 8f;
        [Tooltip("Half the distance between the hands on a pushed object or a wide carried one")]
        public float handSpread = 0.13f;
        [Tooltip("Height of the hands on a pushed object, above the feet")]
        public float pushHandHeight = 0.55f;
        [Tooltip("Share of the pull-up after which the hands leave the lip")]
        [Range(0f, 1f)] public float pullUpHandsRelease = 0.5f;

        [Header("Hands and feet on surfaces (IK)")]
        [Tooltip("Distance from a wrist to the face it holds while climbing")]
        public float handWallOffset = 0.03f;
        [Tooltip("Distance from an ankle to the wall when the toes touch it")]
        public float footWallOffset = 0.07f;
        [Tooltip("A hand or foot this close to a face (past its offset) is put on it; farther away the clip has it off the face")]
        public float contactReach = 0.12f;
        [Tooltip("Feet follow ground up to this much higher or lower than where the rat stands")]
        public float footStepReach = 0.3f;
        [Tooltip("A foot the clip lifts this high is stepping, not standing, and is left to the clip")]
        public float footLiftLimit = 0.12f;

        public Mode Current { get; private set; }

        /// <summary>True when the Animator has the rat controller, so the clips replace placeholder effects.</summary>
        public bool Ready => _ready;

        /// <summary>
        /// Share of the climb clip's root motion that is climbing (0 to 1). Shuffling sideways on a face plays the climb clip
        /// with no climbing of its own, so only this share of its upward movement is used.
        /// </summary>
        public float ClimbRootShare { get; private set; }

        /// <summary>Rat height in world units: the IK distances above are in rat heights.</summary>
        float Size => _rat.Size;

        Animator _animator;
        RatController _rat;
        RatClimb _climb;
        RatGrip _grip;
        RatHidePose _hide;
        bool _ready;
        int _carryLayer = -1;
        float _carryWeight;
        float _carryIK;
        RatClimb.Mode _lastClimbMode;
        Vector3 _lastPosition;
        float _heavyDir = 1f, _climbDir = 1f;
        float _heavyRate, _climbRate, _shimmy, _hangRate = 1f;
        float _feetDown;

        // Per IK goal (index = AvatarIKGoal: left foot, right foot, left hand, right hand): how far the goal is handed to
        // IK for what the rat is doing (eased), how much it touches right now, and where.
        readonly float[] _limbOn = new float[4];
        readonly float[] _limbContact = new float[4];
        readonly Vector3[] _limbTarget = new Vector3[4];
        readonly RaycastHit[] _rayHits = new RaycastHit[8];
        readonly Vector3[] _footTargets = new Vector3[2];
        readonly float[] _footContacts = new float[2];
        readonly bool[] _footOn = new bool[2];

        // How far each moving clip travels per second for this rat (units/s), from the clip's own root motion, along the
        // axis that clip moves on. A rate of (rat speed / clip speed) makes the clip's root motion match the speed asked for.
        bool _speedsKnown;
        float _climbUpSpeed, _climbDownSpeed, _shimmySpeed, _pushSpeed, _pullSpeed;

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
            bool jumpedOff = _lastClimbMode is RatClimb.Mode.Surface or RatClimb.Mode.Edge && !_climb.Active && velocity.y > 0.5f * Size;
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

            // One-off actions: the clip frame is the action's own progress, so it cannot run ahead or lag behind.
            _animator.SetFloat(PickUpTimeId, _grip.PickUpProgress);
            _animator.SetFloat(PutDownTimeId, _grip.PutDownProgress);
            _animator.SetFloat(GrabTimeId, _grip.HeavyGrabProgress);
            _animator.SetFloat(HangCatchTimeId, _climb.HangCatchProgress);
            _animator.SetFloat(PullUpTimeId, _climb.PullUpProgress);
            UpdateFeetDown(mode, dt);

            if (!_speedsKnown) ReadClipSpeeds();
            float t = 1f - Mathf.Exp(-paramSmoothing * dt);
            if (mode == Mode.Heavy)
            {
                // Pushing and pulling: the scripts move the rat; the clip plays as fast as the rat travels.
                // Direction comes from what the player asks for, so the right clip shows from the first frame.
                float intent = _rat.HeavyIntent;
                if (intent != 0f) _heavyDir = intent;
                float along = Mathf.Abs(Vector3.Dot(velocity, transform.forward));
                float rate = Rate(along, _heavyDir > 0f ? _pushSpeed : _pullSpeed);
                _heavyRate = Mathf.Lerp(_heavyRate, rate, t);
                _animator.SetFloat(HeavyDirId, _heavyDir);
                _animator.SetFloat(HeavyRateId, _heavyRate);
            }
            else if (mode == Mode.ClimbSurface)
            {
                // Climbing: the clip moves the rat (root motion), so its rate comes from the speed asked for.
                Vector3 intent = _climb.ClimbIntent;
                float sideways = Mathf.Abs(Vector3.Dot(intent, transform.right));
                if (Mathf.Abs(intent.y) > 0.01f * Size) _climbDir = Mathf.Sign(intent.y);
                float climbing = Rate(Mathf.Abs(intent.y), _climbDir > 0f ? _climbUpSpeed : _climbDownSpeed);
                float rate = Mathf.Max(climbing, Rate(sideways, _climbUpSpeed));
                _climbRate = Mathf.Lerp(_climbRate, rate, t);
                ClimbRootShare = rate > 0.001f ? climbing / rate : 0f;
                _animator.SetFloat(ClimbDirId, _climbDir);
                _animator.SetFloat(ClimbRateId, _climbRate);
            }
            else if (mode == Mode.Hang)
            {
                float sideways = Vector3.Dot(_climb.ClimbIntent, transform.right);
                bool shimmying = Mathf.Abs(sideways) > 0.05f * Size;
                _shimmy = Mathf.Lerp(_shimmy, shimmying ? Mathf.Sign(sideways) : 0f, t);
                // Hanging still breathes at the clip's own pace; shimmying matches the sideways speed.
                _hangRate = Mathf.Lerp(_hangRate, shimmying ? Rate(Mathf.Abs(sideways), _shimmySpeed) : 1f, t);
                _animator.SetFloat(ShimmyId, _shimmy);
                _animator.SetFloat(HangRateId, _hangRate);
            }
        }

        float Rate(float speed, float clipSpeed) => clipSpeed > 0.001f ? Mathf.Min(maxRate, speed / clipSpeed) : 1f;

        /// <summary>
        /// How firmly the feet are held on the top: rising over the end of the pull-up, held while the Animator blends
        /// back to standing, then let go.
        /// </summary>
        void UpdateFeetDown(Mode mode, float dt)
        {
            if (mode == Mode.PullUp)
            {
                float from = Mathf.Min(pullUpFeetDown, 0.96f);
                _feetDown = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, 0.97f, _climb.PullUpProgress));
                return;
            }
            if (_feetDown <= 0f) return;
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            bool stillStandingUp = state.IsName("PullUp") || _animator.IsInTransition(0);
            if (!stillStandingUp) _feetDown = Mathf.MoveTowards(_feetDown, 0f, dt / Mathf.Max(0.01f, feetDownFadeTime));
        }

        float FeetBottom => _animator.leftFeetBottomHeight * transform.lossyScale.y; // foot goals sit at the ankle

        /// <summary>
        /// Lowers the body until the lower foot rests on the floor, never raising it. The pull-up clip ends with the body
        /// higher than standing, so without this the rat finishes the climb on air. Returns how far the body moved.
        /// </summary>
        float KeepFeetDown(float weight)
        {
            float floor = Current == Mode.PullUp ? _climb.StandHeight : transform.position.y;
            float sole = Mathf.Min(_animator.GetIKPosition(AvatarIKGoal.LeftFoot).y, _animator.GetIKPosition(AvatarIKGoal.RightFoot).y)
                         - FeetBottom;
            float lift = sole - floor;
            if (lift <= 0f) return 0f;
            float shift = -lift * weight;
            _animator.bodyPosition += Vector3.up * shift;
            return shift;
        }

        /// <summary>
        /// Clip travel speeds for this rat: the clip's average root speed (Humanoid units) times the avatar's human scale
        /// and the rat's own scale, along the axis the clip moves the rat on (up for climbing, sideways for shimmying).
        /// Pushing uses the full size because a leaning body tilts the clip's own axes; pulling its level part.
        /// </summary>
        void ReadClipSpeeds()
        {
            float scale = _animator.humanScale * transform.lossyScale.y;
            if (scale <= 0f) return;
            foreach (var clip in _animator.runtimeAnimatorController.animationClips)
            {
                Vector3 v = clip.averageSpeed * scale;
                switch (clip.name)
                {
                    case "ClimbUp": _climbUpSpeed = Mathf.Abs(v.y); break;
                    case "ClimbDown": _climbDownSpeed = Mathf.Abs(v.y); break;
                    case "ShimmyLeft":
                    case "ShimmyRight": _shimmySpeed = Mathf.Max(_shimmySpeed, Mathf.Abs(v.x)); break;
                    case "Push": _pushSpeed = v.magnitude; break;
                    case "Pull": _pullSpeed = new Vector2(v.x, v.z).magnitude; break;
                }
            }
            _speedsKnown = true;
        }

        // ---- IK -------------------------------------------------------------------------------------------------

        /// <summary>
        /// Base layer: hands and feet onto what the rat holds or stands on. Carry layer (which owns the arms while
        /// carrying): hands on the carried object. Weights ease in and out so nothing snaps.
        /// </summary>
        void OnAnimatorIK(int layerIndex)
        {
            if (!_ready) return;
            float step = ikBlendSpeed * Time.deltaTime;

            if (layerIndex == 0)
            {
                float shift = _feetDown > 0f ? KeepFeetDown(_feetDown) : 0f;
                PlaceHands(step, shift);
                PlaceFeet(step, shift);
            }
            else if (layerIndex == _carryLayer)
            {
                // The weight comes from RatGrip: it rises as the hands reach the object and falls after setting it down.
                bool handling = TryCarryHands(out Vector3 l, out Vector3 r, out float weight);
                _carryIK = handling ? weight : Mathf.MoveTowards(_carryIK, 0f, step);
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _carryIK);
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _carryIK);
                if (handling)
                {
                    _animator.SetIKPosition(AvatarIKGoal.LeftHand, l);
                    _animator.SetIKPosition(AvatarIKGoal.RightHand, r);
                }
            }
        }

        /// <summary>Where the clip has this goal this frame, after any body shift made in this IK pass.</summary>
        Vector3 Goal(AvatarIKGoal goal, float shift) => _animator.GetIKPosition(goal) + Vector3.up * shift;

        void PlaceHands(float step, float shift)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var goal = side < 0 ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
                Vector3 animated = Goal(goal, shift);
                bool on = false;
                Vector3 target = default;
                float contact = 1f;

                switch (Current)
                {
                    case Mode.Hang:
                        // On the lip from the moment the catch reaches it; each hand keeps its own place along the lip.
                        on = _climb.TryGetLipPoint(animated, side, out target);
                        contact = Mathf.Clamp01(_climb.HangCatchProgress * 2f);
                        break;
                    case Mode.PullUp:
                        // On the lip while the body rises; they let go as the rat climbs onto the top.
                        on = _climb.PullUpProgress <= pullUpHandsRelease && _climb.TryGetLipPoint(animated, side, out target);
                        break;
                    case Mode.ClimbSurface:
                        on = OnFace(animated, handWallOffset * Size, out target, out contact);
                        target.y = Mathf.Min(target.y, _climb.LipY - 0.02f * Size); // nothing to hold above the top
                        break;
                    case Mode.Heavy:
                        on = TryHeavyHand(side, out target);
                        break;
                }
                Place(goal, on, target, contact, step);
            }
        }

        void PlaceFeet(float step, float shift)
        {
            bool standing = _rat.Grounded && !_rat.ExternalControl && _feetDown <= 0f
                            && Current is Mode.Normal or Mode.Heavy or Mode.Hide;
            float lowest = 0f;
            var targets = _footTargets;
            var contacts = _footContacts;
            var on = _footOn;

            for (int i = 0; i < 2; i++)
            {
                var goal = i == 0 ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                Vector3 animated = Goal(goal, shift);
                switch (Current)
                {
                    case Mode.ClimbSurface:
                        on[i] = OnFace(animated, footWallOffset * Size, out targets[i], out contacts[i]);
                        break;
                    case Mode.Hang:
                    case Mode.PullUp:
                        // Feet brace on a wall under the lip when there is one (a cabinet front); under a shelf they hang free.
                        bool early = Current == Mode.Hang || _climb.PullUpProgress < pullUpFeetDown;
                        on[i] = early && OnWallBelowLip(animated, out targets[i], out contacts[i]);
                        break;
                    default:
                        if (standing && OnGround(animated, out targets[i], out contacts[i], out float drop))
                        {
                            on[i] = true;
                            lowest = Mathf.Min(lowest, drop * contacts[i]);
                        }
                        break;
                }
            }

            // A standing foot on lower ground than the rat (a step, a sloping prop) needs the body lowered to reach it.
            if (lowest < 0f)
            {
                float blend = Mathf.Min(_limbOn[0], _limbOn[1]);
                _animator.bodyPosition += Vector3.up * (lowest * blend);
            }

            Place(AvatarIKGoal.LeftFoot, on[0], targets[0], contacts[0], step);
            Place(AvatarIKGoal.RightFoot, on[1], targets[1], contacts[1], step);
        }

        /// <summary>Hands a goal to IK (eased by mode) at the given target, as much as the limb touches it right now.</summary>
        void Place(AvatarIKGoal goal, bool on, Vector3 target, float contact, float step)
        {
            int i = (int)goal;
            _limbOn[i] = Mathf.MoveTowards(_limbOn[i], on ? 1f : 0f, step);
            if (on)
            {
                _limbTarget[i] = target;
                _limbContact[i] = contact;
            }
            float weight = _limbOn[i] * _limbContact[i];
            _animator.SetIKPositionWeight(goal, weight);
            if (weight > 0f) _animator.SetIKPosition(goal, _limbTarget[i]);
        }

        /// <summary>How much a limb touches, from its distance to where it would touch (negative = inside the surface).</summary>
        float Contact(float gap) => gap <= 0f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, gap / Mathf.Max(0.0001f, contactReach * Size));

        /// <summary>The point on the climbed face in front of p, offset from it; how much p touches it.</summary>
        bool OnFace(Vector3 p, float offset, out Vector3 target, out float contact)
        {
            target = p;
            contact = 0f;
            var zone = _climb.Zone;
            if (zone == null) return false;
            float gap = _climb.FaceGap(p) - offset;
            target = p + zone.Forward * gap;
            contact = Contact(gap);
            return true;
        }

        /// <summary>The wall under a lip in front of a foot, if there is one within reach.</summary>
        bool OnWallBelowLip(Vector3 p, out Vector3 target, out float contact)
        {
            target = p;
            contact = 0f;
            var zone = _climb.Zone;
            if (zone == null) return false;
            Vector3 f = zone.Forward;
            float size = Size;
            float back = 0.4f * size;
            if (!Cast(p - f * back, f, back + (footWallOffset + contactReach) * size, out RaycastHit hit)) return false;
            float gap = hit.distance - back - footWallOffset * size;
            target = p + f * gap;
            contact = Contact(gap);
            return true;
        }

        /// <summary>
        /// The ground under a standing foot: the clip's own foot height kept above whatever is under it. Feet the clip
        /// lifts (stepping) are left alone. drop is how far that ground is below the rat's own footing.
        /// </summary>
        bool OnGround(Vector3 p, out Vector3 target, out float contact, out float drop)
        {
            target = p;
            contact = 0f;
            drop = 0f;
            float footing = transform.position.y;
            float lift = p.y - FeetBottom - footing;
            float size = Size;
            Vector3 from = new Vector3(p.x, footing + footStepReach * size, p.z);
            if (!Cast(from, Vector3.down, footStepReach * size * 2f, out RaycastHit hit)) return false;
            drop = hit.point.y - footing;
            target = p + Vector3.up * drop;
            contact = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f * size, footLiftLimit * size, lift));
            return true;
        }

        /// <summary>Nearest solid hit that is not the rat itself or what it carries.</summary>
        bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit best)
        {
            best = default;
            int count = Physics.RaycastNonAlloc(origin, direction, _rayHits, distance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Transform held = _grip.Held != null ? _grip.Held.transform : null;
            for (int i = 0; i < count; i++)
            {
                var c = _rayHits[i].collider;
                if (c.transform.root == transform.root) continue;
                if (held != null && c.transform.IsChildOf(held)) continue;
                if (_rayHits[i].distance < nearest) { nearest = _rayHits[i].distance; best = _rayHits[i]; }
            }
            return nearest < float.MaxValue;
        }

        bool TryHeavyHand(int side, out Vector3 point)
        {
            point = default;
            var heavy = _grip.HeavyGripped;
            var box = heavy != null ? heavy.GetComponentInChildren<Collider>() : null;
            if (box == null) return false;
            Vector3 chest = transform.position + Vector3.up * (pushHandHeight * Size);
            point = box.ClosestPoint(chest + transform.right * (side * handSpread * Size));
            return true;
        }

        /// <summary>
        /// Each hand goes to the point of the carried object nearest to where the carry clip already holds it. That point
        /// is always within reach and moves smoothly, so the arms never stretch for an unreachable side or flip.
        /// The object's pose is computed for this frame, not read from its transform, which only moves after animation.
        /// </summary>
        bool TryCarryHands(out Vector3 left, out Vector3 right, out float weight)
        {
            left = right = default;
            if (!_grip.TryGetHandledPose(out Carryable item, out Vector3 position, out Quaternion rotation, out weight)) return false;
            Vector3 centre = position + rotation * item.LocalCenter;
            left = OnSurface(centre, rotation, item.HalfSize, _animator.GetIKPosition(AvatarIKGoal.LeftHand));
            right = OnSurface(centre, rotation, item.HalfSize, _animator.GetIKPosition(AvatarIKGoal.RightHand));
            return true;
        }

        /// <summary>The point on the surface of a box (centre, rotation, half size) nearest to p.</summary>
        static Vector3 OnSurface(Vector3 centre, Quaternion rotation, Vector3 half, Vector3 p)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (p - centre);
            Vector3 clamped = new Vector3(
                Mathf.Clamp(local.x, -half.x, half.x),
                Mathf.Clamp(local.y, -half.y, half.y),
                Mathf.Clamp(local.z, -half.z, half.z));

            if (clamped == local) // inside: push out through the nearest face
            {
                Vector3 room = half - new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
                if (room.x <= room.y && room.x <= room.z) clamped.x = Mathf.Sign(local.x) * half.x;
                else if (room.y <= room.z) clamped.y = Mathf.Sign(local.y) * half.y;
                else clamped.z = Mathf.Sign(local.z) * half.z;
            }
            return centre + rotation * clamped;
        }

        /// <summary>
        /// The carry layer overrides the arms, so it is faded out when nothing is carried; an empty state on a
        /// layer at full weight would keep holding the last arm pose.
        /// </summary>
        void UpdateCarryLayer(bool carrying, float dt)
        {
            if (_carryLayer < 0) return;
            bool busy = carrying || _grip.PutDownProgress < 1f
                                 || _animator.GetCurrentAnimatorStateInfo(_carryLayer).IsName("PutDown")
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
