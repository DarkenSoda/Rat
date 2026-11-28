using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Climbing on designer-marked zones only. Hands must be empty; releasing grip means falling.
    ///  Surface: W up / S down / A,D sideways (depth-axis faces), W at the top pulls up.
    ///  Edge: hang below the lip, A/D along the lip, W pulls up.
    ///  Space: jump off backwards, away from the face. With grip still held the rat can catch another zone.
    /// Started by <see cref="RatGrip"/>.
    ///
    /// Climbing and shimmying move by the clip's own root motion (<see cref="OnAnimatorMove"/>), kept on the face and
    /// inside the zone, so hands and feet stay where the clip plants them. The catch and the pull-up follow the clip's
    /// root path, fitted between where the rat is and where it has to end up. Input only sets how fast the clip plays
    /// (<see cref="ClimbIntent"/>). Without the rat Animator the rat moves at the same speeds without the clips.
    ///
    /// Settings are in rat heights and scaled by <see cref="RatSize"/>; zone positions are world values. Sideways input
    /// follows <see cref="RatView"/>, so D always moves the rat to the right of the screen.
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatInput))]
    public class RatClimb : MonoBehaviour
    {
        [Header("Reach")]
        public float catchRadius = 0.5f;
        public float chestHeight = 0.7f;
        [Range(0f, 1f)] public float facingDot = 0.5f;
        public float regripCooldown = 0.3f;

        [Header("Climb")]
        public float climbSpeed = 1.2f;
        public float shuffleSpeed = 1.5f;
        [Tooltip("Distance between the rat and the face while climbing")]
        public float holdDistance = 0.35f;
        [Tooltip("At the top of a climbable face the rat is this far below the top; with the climb clip the hands then reach the top, as on an edge")]
        public float hangDrop = 1.12f;
        public float snapSpeed = 7.5f;

        [Header("Hanging from an edge")]
        [Tooltip("Rat feet are this far below the lip while hanging; with the hang clip the hands then reach the lip")]
        public float edgeHangDrop = 1.12f;
        [Tooltip("Distance between the rat and the lip while hanging. The hang clip holds the hands almost straight above the body, so this is about how far the fingers reach over the lip")]
        public float edgeHoldDistance = 0.08f;
        [Tooltip("Half the distance between the hands on the lip")]
        public float edgeHandSpacing = 0.11f;
        [Tooltip("Time from catching an edge to hanging still. The catch clip is shown for the same progress")]
        public float hangCatchTime = 0.53f;
        [Tooltip("Share of the way into the hang over the catch (0 to 1, may overshoot as the body swings). Baked from the clip by Rat / Build Rat Animator")]
        public AnimationCurve hangCatchPath = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Time to climb over the top and stand up. The Animator shows the pull-up frame for the same progress")]
        public float pullUpTime = 3.2f;
        [Tooltip("Share of the height gained over the pull-up (0 to 1). Baked from the clip by Rat / Build Rat Animator")]
        public AnimationCurve pullUpRise = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Share of the move onto the top over the pull-up (0 to 1). Baked from the clip by Rat / Build Rat Animator")]
        public AnimationCurve pullUpForward = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Jump off backwards")]
        public float jumpOffSpeed = 3.5f;
        [Range(0.3f, 1.2f)] public float jumpOffVerticalScale = 0.8f;

        public enum Mode { None, Surface, Edge, PullUp }

        public Mode CurrentMode { get; private set; }
        public bool Active => CurrentMode != Mode.None;

        /// <summary>0 to 1 over the pull-up; 0 when not pulling up.</summary>
        public float PullUpProgress => CurrentMode == Mode.PullUp ? Mathf.Clamp01(_pullT) : 0f;

        /// <summary>Height the rat stands at on the top once the pull-up ends (only meaningful while pulling up).</summary>
        public float StandHeight => _pullEnd.y;

        /// <summary>0 to 1 from catching an edge until hanging still; 1 once settled or when not on an edge.</summary>
        public float HangCatchProgress => CurrentMode == Mode.Edge ? Mathf.Clamp01(_catchT) : 1f;

        /// <summary>Set after a pull-up. Grip must be released once before anything else can be gripped.</summary>
        public bool NeedsRelease { get; set; }

        /// <summary>
        /// How fast the player asks the rat to move along the face while climbing or hanging (world units/s): up/down on a
        /// climbable face, sideways on a face or an edge. Zero at a zone's end. The clips play at the rate that matches it.
        /// </summary>
        public Vector3 ClimbIntent { get; private set; }

        /// <summary>The zone being climbed, hung from or pulled up onto; null when not climbing.</summary>
        public ClimbZone Zone => _surface != null ? _surface : _edge;

        /// <summary>Height of the lip the hands hold: the edge's lip or the top of the climbable face.</summary>
        public float LipY => _edge != null ? _edge.lipY : _surface != null ? _surface.TopY : 0f;

        RatController _rat;
        RatInput _input;
        Animator _animator;
        RatAnimation _animation;
        ClimbSurface _surface;
        ClimbEdge _edge;
        float _lateral;
        float _y;
        float _cooldownUntil;
        Vector3 _pullStart, _pullEnd, _pullFace, _pullCloser;
        float _pullT;
        Vector3 _catchFrom;
        float _catchT = 1f;
        readonly Collider[] _hits = new Collider[16];

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
            _animator = GetComponent<Animator>();
            _animation = GetComponent<RatAnimation>();
        }

        /// <summary>True when the clips move the rat (the rat Animator is set up).</summary>
        bool RootMotion => _animation != null && _animation.Ready;

        float Size => _rat.Size;
        float HangDrop => hangDrop * Size;
        float EdgeHangDrop => edgeHangDrop * Size;
        float HoldDistance => holdDistance * Size;
        float EdgeHoldDistance => edgeHoldDistance * Size;
        /// <summary>Space kept between the rat and each end of a zone.</summary>
        float EndMargin => 0.3f * Size;

        /// <summary>Try to catch a marked edge or surface in front of the rat. Empty hands only (checked by the caller).</summary>
        public bool TryStart()
        {
            if (Active || Time.time < _cooldownUntil) return false;

            Vector3 center = transform.position + Vector3.up * (chestHeight * Size);
            int count = Physics.OverlapSphereNonAlloc(center, catchRadius * Size, _hits, ~0, QueryTriggerInteraction.Collide);

            ClimbSurface bestSurface = null;
            ClimbEdge bestEdge = null;
            float surfaceDist = float.MaxValue, edgeDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var zone = _hits[i].GetComponent<ClimbZone>();
                if (zone == null) continue;
                if (Vector3.Dot(transform.forward, zone.Forward) < facingDot) continue;

                float d = (zone.Zone.ClosestPoint(center) - center).sqrMagnitude;
                if (zone is ClimbSurface s && d < surfaceDist) { bestSurface = s; surfaceDist = d; }
                else if (zone is ClimbEdge e && d < edgeDist) { bestEdge = e; edgeDist = d; }
            }

            // In the air a lip is what we reach for first; on the ground a climbable face wins.
            bool edgeFirst = !_rat.Grounded;
            if (edgeFirst && bestEdge != null) return BeginEdge(bestEdge);
            if (bestSurface != null) return BeginSurface(bestSurface);
            if (bestEdge != null) return BeginEdge(bestEdge);
            return false;
        }

        bool BeginSurface(ClimbSurface surface)
        {
            _surface = surface;
            _edge = null;
            _rat.BeginExternalControl(true);
            CurrentMode = Mode.Surface;
            _lateral = SidewaysCoordinate(surface, transform.position);
            ClampLateral(surface);
            _y = Mathf.Clamp(transform.position.y, LowestY(surface), surface.TopY - HangDrop);
            return true;
        }

        bool BeginEdge(ClimbEdge edge)
        {
            _edge = edge;
            _surface = null;
            _rat.BeginExternalControl(true);
            CurrentMode = Mode.Edge;
            _lateral = SidewaysCoordinate(edge, transform.position);
            ClampLateral(edge);
            _y = edge.lipY - EdgeHangDrop;
            _catchFrom = transform.position;
            _catchT = 0f;
            return true;
        }

        void Update()
        {
            switch (CurrentMode)
            {
                case Mode.Surface: UpdateSurface(); break;
                case Mode.Edge: UpdateEdge(); break;
                case Mode.PullUp: UpdatePullUp(); break;
            }
        }

        void UpdateSurface()
        {
            var s = _surface;
            if (!_input.GripHeld) { Drop(); return; }
            if (_input.ConsumeJump()) { JumpOff(s.Forward); return; }

            Vector2 move = _input.Move;
            // Sideways has no clip of its own, so it is moved here; the climb clip only plays along with it.
            float sideways = s.allowSideways && s.FacesView ? LateralSpeed(s, move.x) : 0f;
            _lateral += sideways * Time.deltaTime;
            ClampLateral(s);

            float topY = s.TopY - HangDrop;
            if (_y <= LowestY(s) + 0.001f && move.y < 0f)
            {
                _y = LowestY(s);
                Drop(); // climbed down to the bottom: step off
                NeedsRelease = true; // don't re-catch the same face while grip is still held
                return;
            }
            if (_y >= topY - 0.001f && move.y > 0.1f)
            {
                _y = topY;
                if (s.allowPullUp && BeginPullUp(s, s.TopY, s.pullUpDepth)) return;
            }

            float vertical = move.y * climbSpeed * Size;
            ClimbIntent = LateralAxis(s) * sideways + Vector3.up * vertical;
            if (RootMotion) return; // OnAnimatorMove climbs by the clip and places the rat

            _y = Mathf.Clamp(_y + vertical * Time.deltaTime, LowestY(s), topY);
            ApplyPose(s, _lateral, _y, HoldDistance);
        }

        void UpdateEdge()
        {
            var e = _edge;
            if (!_input.GripHeld) { Drop(); return; }

            // Catching: the rat swings into the hang along the catch clip's own path, over the time the clip is shown.
            ClimbIntent = Vector3.zero;
            if (_catchT < 1f)
            {
                _catchT += Time.deltaTime / Mathf.Max(0.05f, hangCatchTime);
                float s = RootMotion ? hangCatchPath.Evaluate(Mathf.Clamp01(_catchT)) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_catchT));
                _rat.SetPosition(Vector3.LerpUnclamped(_catchFrom, HangPosition(e, _lateral, e.lipY - EdgeHangDrop, EdgeHoldDistance), s));
                _rat.FaceDirection(e.Forward, 20f);
                return;
            }

            if (_input.ConsumeJump()) { JumpOff(e.Forward); return; }

            Vector2 move = _input.Move;
            if (move.y > 0.1f && BeginPullUp(e, e.lipY, e.pullUpDepth)) return;

            float sideways = e.allowShuffle && e.FacesView ? LateralSpeed(e, move.x) : 0f;
            ClimbIntent = LateralAxis(e) * sideways;
            if (RootMotion) return; // OnAnimatorMove shimmies by the clip and places the rat

            _lateral += sideways * Time.deltaTime;
            ClampLateral(e);
            ApplyPose(e, _lateral, e.lipY - EdgeHangDrop, EdgeHoldDistance);
        }

        /// <summary>
        /// Root motion while climbing or hanging: the clip's own movement this frame, kept to what the zone allows
        /// (up and down a face, along a lip). Everywhere else the scripts move the rat and the clip's movement is unused.
        /// </summary>
        void OnAnimatorMove()
        {
            if (!RootMotion || _animator == null) return;
            Vector3 delta = _animator.deltaPosition;

            if (CurrentMode == Mode.Surface && _surface != null)
            {
                // Only the share of the clip that is climbing counts: shuffling sideways plays the clip in place.
                _y = Mathf.Clamp(_y + delta.y * _animation.ClimbRootShare, LowestY(_surface), _surface.TopY - HangDrop);
                ApplyPose(_surface, _lateral, _y, HoldDistance);
            }
            else if (CurrentMode == Mode.Edge && _edge != null && _catchT >= 1f)
            {
                // Only while shimmying, and only the way the player asks: hanging still never drifts along the lip.
                float asked = Vector3.Dot(ClimbIntent, LateralAxis(_edge));
                float moved = Vector3.Dot(delta, LateralAxis(_edge));
                if (asked != 0f) _lateral += Mathf.Sign(asked) * Mathf.Max(0f, moved * Mathf.Sign(asked));
                ClampLateral(_edge);
                ApplyPose(_edge, _lateral, _edge.lipY - EdgeHangDrop, EdgeHoldDistance);
            }
        }

        /// <summary>Starts climbing over the top, unless something the rat could not push aside stands where it would end up.</summary>
        bool BeginPullUp(ClimbZone zone, float topY, float depth)
        {
            Vector3 f = zone.Forward;
            if (!FindLanding(zone, topY, depth, out Vector3 end)) return false;

            _pullEnd = end;
            _pullStart = transform.position;
            // The pull-up clip holds the hands almost straight above the body, as when hanging. From a climbable face the
            // rat is farther back, so over the start of the pull-up it closes in to the hanging distance.
            _pullCloser = f * Mathf.Max(0f, FaceGap(_pullStart) - EdgeHoldDistance);
            _pullFace = f;
            _pullT = 0f;
            ClimbIntent = Vector3.zero;
            CurrentMode = Mode.PullUp;
            return true;
        }

        /// <summary>
        /// Where the rat stands after climbing over the top: past the face by the zone's pull-up depth, on whatever surface
        /// is really there (a counter top can sit a little above the cabinet it covers). When that spot is taken (a pot, the
        /// sink basin) nearby spots are tried: a little nearer or farther, a little to either side. False when none is free.
        /// </summary>
        bool FindLanding(ClimbZone zone, float topY, float depth, out Vector3 end)
        {
            float size = Size;
            float half = Mathf.Max(0f, zone.HalfWidth - EndMargin);
            foreach (float d in LandingDepths)
                foreach (float side in LandingSides)
                {
                    float lateral = Mathf.Clamp(_lateral + side * size, zone.CenterAlongFace - half, zone.CenterAlongFace + half);
                    Vector3 p = zone.PointAt(lateral, topY, -depth * d);
                    if (!GroundAt(p, topY, out float ground)) continue;
                    end = new Vector3(p.x, ground + 0.02f * size, p.z);
                    if (RoomToStand(end)) return true;
                }
            end = default;
            return false;
        }

        static readonly float[] LandingDepths = { 1f, 0.7f, 1.4f, 0.45f, 1.8f };
        static readonly float[] LandingSides = { 0f, 0.25f, -0.25f, 0.5f, -0.5f };
        readonly RaycastHit[] _groundHits = new RaycastHit[8];

        /// <summary>The highest surface at this spot within a short step of the climbed top (not the rat, not a trigger).</summary>
        bool GroundAt(Vector3 p, float topY, out float ground)
        {
            float size = Size;
            float from = topY + 0.5f * size, reach = 0.9f * size;
            int count = Physics.RaycastNonAlloc(new Vector3(p.x, from, p.z), Vector3.down, _groundHits, reach, ~0, QueryTriggerInteraction.Ignore);
            ground = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                var c = _groundHits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue; // loose props are not ground
                ground = Mathf.Max(ground, _groundHits[i].point.y);
            }
            return ground > float.MinValue;
        }

        /// <summary>
        /// True when the rat's body fits standing at this point. Light loose props and anything the rat could carry are
        /// fine (they get nudged aside); anything fixed or heavy is not: the rat would appear inside it and physics would
        /// fling it.
        /// </summary>
        bool RoomToStand(Vector3 feet)
        {
            var cc = GetComponent<CharacterController>();
            float scale = transform.lossyScale.y;
            float radius = cc != null ? cc.radius * transform.lossyScale.x * 0.9f : 0.3f * Size;
            float height = cc != null ? cc.height * scale : Size;
            Vector3 bottom = feet + Vector3.up * (radius + 0.01f * Size);
            Vector3 top = feet + Vector3.up * Mathf.Max(radius + 0.01f * Size, height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = _hits[i];
                if (c.transform.IsChildOf(transform)) continue;
                var body = c.attachedRigidbody;
                if (body != null && ((!body.isKinematic && body.mass <= _rat.pushMaxMass) || body.GetComponent<Carryable>() != null)) continue;
                return false;
            }
            return true;
        }

        void UpdatePullUp()
        {
            // The body follows the clip's own path: first it rises with the hands on the lip, then it moves onto the top
            // and stands. Rise and forward come from the clip, so the shown frame and the position always agree.
            _pullT += Time.deltaTime / Mathf.Max(0.05f, pullUpTime);
            float t = Mathf.Clamp01(_pullT);
            float rise = pullUpRise.Evaluate(t);
            // Never away from the face: the clip leans back a few centimetres, but as a share of a long path onto a
            // deep top that would carry the rat out of reach of the lip.
            float forward = Mathf.Max(0f, pullUpForward.Evaluate(t));
            Vector3 start = _pullStart + _pullCloser * Mathf.SmoothStep(0f, 1f, t / 0.15f);
            Vector3 p = Vector3.LerpUnclamped(new Vector3(start.x, 0f, start.z), new Vector3(_pullEnd.x, 0f, _pullEnd.z), forward);
            p.y = Mathf.LerpUnclamped(_pullStart.y, _pullEnd.y, rise);
            _rat.SetPosition(p);
            _rat.FaceDirection(_pullFace);

            if (_pullT >= 1f)
            {
                _rat.SetPosition(_pullEnd);
                Finish(Vector3.zero, 0f);
                NeedsRelease = true;
            }
        }

        void Drop() => Finish(Vector3.zero, 0f);

        void JumpOff(Vector3 faceForward)
        {
            Vector3 away = -faceForward * (jumpOffSpeed * Size);
            Finish(away, _rat.JumpVelocity * jumpOffVerticalScale);
        }

        void Finish(Vector3 horizontalVelocity, float verticalVelocity)
        {
            CurrentMode = Mode.None;
            ClimbIntent = Vector3.zero;
            _surface = null;
            _edge = null;
            _cooldownUntil = Time.time + regripCooldown;
            _rat.EndExternalControl(horizontalVelocity, verticalVelocity);
        }

        /// <summary>
        /// Where a hand holds the lip (an edge's lip, or the top of a climbable face while pulling up onto it), near the
        /// given point: the hand keeps its own place along the lip, so shimmying goes hand over hand.
        /// The hands never cross: side -1 (left) stays left of side 1 (right) by at least edgeHandSpacing.
        /// False when not holding a lip.
        /// </summary>
        public bool TryGetLipPoint(Vector3 near, int side, out Vector3 point)
        {
            point = default;
            bool holding = (CurrentMode == Mode.Edge && _edge != null) || (CurrentMode == Mode.PullUp && Zone != null);
            if (!holding) return false;
            var zone = Zone;
            Vector3 f = zone.Forward;
            Vector3 right = zone.Right;
            // Along the lip, measured to the rat's right: where the clip has the hand, kept on its own side and in reach.
            Vector3 body = HangPosition(zone, _lateral, 0f, 0f);
            float along = Vector3.Dot(near - body, right);
            float size = Size, spacing = edgeHandSpacing * size;
            along = side < 0 ? Mathf.Clamp(along, -0.3f * size, -spacing * 0.5f) : Mathf.Clamp(along, spacing * 0.5f, 0.3f * size);
            Vector3 lip = new Vector3(body.x, LipY, body.z) + right * along;
            // ...and never past the end of the zone.
            float c = zone.Lateral(lip);
            float clamped = Mathf.Clamp(c, zone.CenterAlongFace - zone.HalfWidth, zone.CenterAlongFace + zone.HalfWidth);
            lip += LateralAxis(zone) * (clamped - c);
            point = lip + f * (0.03f * size); // fingers just over the top
            return true;
        }

        /// <summary>
        /// Signed distance from a point to the face being climbed, positive on the rat's side. On an edge this is the lip's
        /// plane; whether there is a wall under it is for the caller to find out.
        /// </summary>
        public float FaceGap(Vector3 p)
        {
            var zone = Zone;
            return zone == null ? float.PositiveInfinity : zone.Gap(p);
        }

        // ---- geometry helpers ---------------------------------------------------------------------------

        static float SidewaysCoordinate(ClimbZone zone, Vector3 p) => zone.Lateral(p);

        /// <summary>
        /// Lowest the rat climbs on a face: its bottom, or for a face shorter than the hang (a chair back's top rail) the
        /// hang under its top, so the hands are on the top and not above it.
        /// </summary>
        float LowestY(ClimbSurface s) => Mathf.Min(s.BottomY, s.TopY - HangDrop);

        /// <summary>The direction the sideways coordinate runs along.</summary>
        static Vector3 LateralAxis(ClimbZone zone) => zone.Right;

        /// <summary>
        /// Sideways speed along the zone's lateral axis for this input (right of the screen is positive input), zero when
        /// the rat is already at that end of the zone.
        /// </summary>
        float LateralSpeed(ClimbZone zone, float input)
        {
            // The zone's axis may run right to left on screen (a face looking toward the camera).
            input *= Vector3.Dot(RatView.Right, LateralAxis(zone)) < 0f ? -1f : 1f;
            float half = Mathf.Max(0f, zone.HalfWidth - EndMargin);
            float offset = _lateral - zone.CenterAlongFace;
            if ((input > 0f && offset >= half - 0.001f) || (input < 0f && offset <= -half + 0.001f)) return 0f;
            return input * shuffleSpeed * Size;
        }

        void ClampLateral(ClimbZone zone)
        {
            float half = Mathf.Max(0f, zone.HalfWidth - EndMargin);
            float c = zone.CenterAlongFace;
            _lateral = Mathf.Clamp(_lateral, c - half, c + half);
        }

        void ApplyPose(ClimbZone zone, float lateral, float y, float hold)
        {
            _rat.SetPosition(Vector3.MoveTowards(transform.position, HangPosition(zone, lateral, y, hold), snapSpeed * Size * Time.deltaTime));
            _rat.FaceDirection(zone.Forward);
        }

        static Vector3 HangPosition(ClimbZone zone, float lateral, float y, float hold) => zone.PointAt(lateral, y, hold);
    }
}
