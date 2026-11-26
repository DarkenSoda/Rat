using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Climbing on designer-marked zones only. Hands must be empty; releasing grip means falling.
    ///  Surface: W up / S down / A,D sideways (depth-axis faces), W at the top pulls up.
    ///  Edge: hang below the lip, A/D along the lip, W pulls up.
    ///  Space: jump off backwards, away from the face. With grip still held the rat can catch another zone.
    /// Started by <see cref="RatGrip"/>.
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
        public float climbSpeed = 1.6f;
        public float shuffleSpeed = 2f;
        [Tooltip("Distance between the rat and the face while climbing")]
        public float holdDistance = 0.35f;
        [Tooltip("Rat feet are this far below the lip or the top while hanging")]
        public float hangDrop = 0.95f;
        public float snapSpeed = 10f;

        [Header("Hanging from an edge")]
        [Tooltip("Rat feet are this far below the lip while hanging; with the hang clip the hands then reach the lip")]
        public float edgeHangDrop = 1.12f;
        [Tooltip("Distance between the rat and the face below the lip while hanging")]
        public float edgeHoldDistance = 0.16f;
        [Tooltip("Half the distance between the hands on the lip")]
        public float edgeHandSpacing = 0.11f;
        public float pullUpTime = 0.5f;
        public float pullUpArc = 0.25f;

        [Header("Jump off backwards")]
        public float jumpOffSpeed = 3.5f;
        [Range(0.3f, 1.2f)] public float jumpOffVerticalScale = 0.8f;

        public enum Mode { None, Surface, Edge, PullUp }

        public Mode CurrentMode { get; private set; }
        public bool Active => CurrentMode != Mode.None;

        /// <summary>Set after a pull-up. Grip must be released once before anything else can be gripped.</summary>
        public bool NeedsRelease { get; set; }

        RatController _rat;
        RatInput _input;
        ClimbSurface _surface;
        ClimbEdge _edge;
        float _lateral;
        float _y;
        float _cooldownUntil;
        Vector3 _pullStart, _pullEnd, _pullFace;
        float _pullT;
        readonly Collider[] _hits = new Collider[16];

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
        }

        /// <summary>Try to catch a marked edge or surface in front of the rat. Empty hands only (checked by the caller).</summary>
        public bool TryStart()
        {
            if (Active || Time.time < _cooldownUntil) return false;

            Vector3 center = transform.position + Vector3.up * chestHeight;
            int count = Physics.OverlapSphereNonAlloc(center, catchRadius, _hits, ~0, QueryTriggerInteraction.Collide);

            ClimbSurface bestSurface = null;
            ClimbEdge bestEdge = null;
            float surfaceDist = float.MaxValue, edgeDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var zone = _hits[i].GetComponent<ClimbZone>();
                if (zone == null) continue;
                if (Vector3.Dot(transform.forward, zone.Forward) < facingDot) continue;

                float d = (zone.WorldBounds.ClosestPoint(center) - center).sqrMagnitude;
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
            _y = Mathf.Clamp(transform.position.y, surface.BottomY, surface.TopY - hangDrop);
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
            _y = edge.lipY - edgeHangDrop;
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
            if (s.allowSideways && s.FacesDepthAxis)
            {
                _lateral += move.x * shuffleSpeed * Time.deltaTime;
                ClampLateral(s);
            }

            _y += move.y * climbSpeed * Time.deltaTime;

            float topY = s.TopY - hangDrop;
            if (_y <= s.BottomY && move.y < 0f)
            {
                _y = s.BottomY;
                Drop(); // climbed down to the bottom: step off
                NeedsRelease = true; // don't re-catch the same face while grip is still held
                return;
            }
            if (_y >= topY)
            {
                _y = topY;
                if (move.y > 0.1f)
                {
                    BeginPullUp(s, s.TopY, s.pullUpDepth);
                    return;
                }
            }

            ApplyPose(s, _lateral, _y, holdDistance);
        }

        void UpdateEdge()
        {
            var e = _edge;
            if (!_input.GripHeld) { Drop(); return; }
            if (_input.ConsumeJump()) { JumpOff(e.Forward); return; }

            Vector2 move = _input.Move;
            if (e.allowShuffle && e.FacesDepthAxis)
            {
                _lateral += move.x * shuffleSpeed * Time.deltaTime;
                ClampLateral(e);
            }

            if (move.y > 0.1f)
            {
                BeginPullUp(e, e.lipY, e.pullUpDepth);
                return;
            }

            ApplyPose(e, _lateral, e.lipY - edgeHangDrop, edgeHoldDistance);
        }

        void BeginPullUp(ClimbZone zone, float topY, float depth)
        {
            Vector3 f = zone.Forward;
            float plane = zone.FacePlaneCoordinate;
            if (zone.FacesDepthAxis)
            {
                _pullEnd = new Vector3(_lateral, topY + 0.02f, plane + f.z * depth);
            }
            else
            {
                _pullEnd = new Vector3(plane + f.x * depth, topY + 0.02f, _lateral);
            }
            _pullStart = transform.position;
            _pullFace = f;
            _pullT = 0f;
            CurrentMode = Mode.PullUp;
        }

        void UpdatePullUp()
        {
            _pullT += Time.deltaTime / Mathf.Max(0.05f, pullUpTime);
            float t = Mathf.Clamp01(_pullT);
            float eased = t * t * (3f - 2f * t);
            Vector3 p = Vector3.Lerp(_pullStart, _pullEnd, eased);
            p.y += Mathf.Sin(t * Mathf.PI) * pullUpArc;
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
            Vector3 away = -faceForward * jumpOffSpeed;
            Finish(away, _rat.JumpVelocity * jumpOffVerticalScale);
        }

        void Finish(Vector3 horizontalVelocity, float verticalVelocity)
        {
            CurrentMode = Mode.None;
            _surface = null;
            _edge = null;
            _cooldownUntil = Time.time + regripCooldown;
            _rat.EndExternalControl(horizontalVelocity, verticalVelocity);
        }

        /// <summary>Where a hand grips the lip while hanging (side -1 = left, 1 = right). False when not on an edge.</summary>
        public bool TryGetEdgeHandPoint(int side, out Vector3 point)
        {
            point = default;
            if (CurrentMode != Mode.Edge || _edge == null) return false;
            Vector3 f = _edge.Forward;
            Vector3 right = Vector3.Cross(Vector3.up, f);
            float plane = _edge.FacePlaneCoordinate;
            Vector3 lip = _edge.FacesDepthAxis
                ? new Vector3(transform.position.x, _edge.lipY, plane)
                : new Vector3(plane, _edge.lipY, transform.position.z);
            point = lip + right * (side * edgeHandSpacing) + f * 0.03f; // fingers just over the top
            return true;
        }

        // ---- geometry helpers ---------------------------------------------------------------------------

        static float SidewaysCoordinate(ClimbZone zone, Vector3 p) => zone.FacesDepthAxis ? p.x : p.z;

        void ClampLateral(ClimbZone zone)
        {
            float half = Mathf.Max(0f, zone.HalfWidth - 0.3f);
            float c = zone.CenterAlongFace;
            _lateral = Mathf.Clamp(_lateral, c - half, c + half);
        }

        void ApplyPose(ClimbZone zone, float lateral, float y, float hold)
        {
            Vector3 f = zone.Forward;
            float plane = zone.FacePlaneCoordinate;
            Vector3 target = zone.FacesDepthAxis
                ? new Vector3(lateral, y, plane - f.z * hold)
                : new Vector3(plane - f.x * hold, y, lateral);

            _rat.SetPosition(Vector3.MoveTowards(transform.position, target, snapSpeed * Time.deltaTime));
            _rat.FaceDirection(f);
        }
    }
}
