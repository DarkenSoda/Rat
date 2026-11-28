using Unity.Cinemachine;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Sits on the camera follow target. Cinemachine does the damped following; this script
    ///  - places the target at the rat (clamped so the kitchen edges stay in frame),
    ///  - eases the camera in when the rat goes deeper (W) and out when it comes closer (S).
    /// The player never controls the camera.
    ///
    /// The camera's own facing (the RatCamera's yaw, snapped to a world axis) is the view: it sets <see cref="RatView"/>,
    /// so input and climbing follow the screen whichever way the kitchen faces. Lateral limits are measured along the
    /// screen's right, depth along the view direction. Distances are world units, set per scene.
    /// </summary>
    public class RatCameraRig : MonoBehaviour
    {
        public Transform rat;
        public CinemachineFollow follow;

        [Header("Target (close camera, about 10 rat heights from the rat)")]
        public float lookHeight = 0.9f;
        [Tooltip("Camera height above the look point")]
        public float cameraRise = 1.2f;
        [Tooltip("The look point stops this far from the kitchen ends (along the screen's right), so a wall fills the edge of the frame")]
        public float lookMinX = -26.5f;
        public float lookMaxX = 34.5f;
        public float lookMinY = 1.2f;
        [Tooltip("The camera never goes above this height (just under the ceiling)")]
        public float maxCameraY = 1000f;

        [Header("Depth zoom (camera distance from the target)")]
        [Tooltip("Depth (along the view direction) where the rat is closest to the camera")]
        public float depthNear = -0.8f;
        [Tooltip("Depth (along the view direction) where the rat is farthest from the camera")]
        public float depthFar = 9f;
        [Tooltip("Camera distance when the rat is at the front (closer): more kitchen visible")]
        public float frontDistance = 10.5f;
        [Tooltip("Camera distance when the rat is deepest: eases in")]
        public float backDistance = 8.5f;
        public float zoomSmoothTime = 0.8f;

        [Header("Keeping the rat in view")]
        [Tooltip("When furniture hides the rat, the camera swings around it or rises or dips until the rat is seen")]
        public bool avoidOcclusion = true;
        [Tooltip("Turns around the rat tried, in degrees")]
        public float[] turnAngles = { 0f, 12f, -12f, 24f, -24f, 36f, -36f, 50f, -50f };
        [Tooltip("Camera height multipliers tried with each turn: as set, higher (over the table), lower (under a tablecloth)")]
        public float[] riseFactors = { 1f, 1.8f, 0.4f, 2.6f };
        [Tooltip("Seconds between visibility checks")]
        public float checkInterval = 0.1f;
        [Tooltip("The view must stay blocked this long before the camera moves (a chair leg passing by does not swing it)")]
        public float blockedDelay = 0.25f;
        [Tooltip("The plain view must stay clear this long before the camera goes back to it")]
        public float returnDelay = 1f;
        public float turnSmoothTime = 0.7f;
        [Tooltip("Fastest the camera swings around the rat, degrees per second")]
        public float maxTurnSpeed = 70f;
        [Tooltip("What can hide the rat. Ignore Raycast (invisible barriers) never does")]
        public LayerMask occluders = Physics.DefaultRaycastLayers & ~(1 << 2);

        /// <summary>True while the camera has a clear line to the rat (see <see cref="RatReveal"/>).</summary>
        public bool RatVisible { get; private set; } = true;

        float _distance;
        float _distanceVelocity;
        float _turn, _turnVelocity, _turnWanted;
        float _rise = 1f, _riseVelocity, _riseWanted = 1f;
        float _nextCheck, _blockedFor, _plainClearFor;

        [Header("Camera zones")]
        [Tooltip("Seconds to blend into and out of a CameraZone's angle")]
        public float zoneBlendTime = 0.9f;
        float _zoneTurn, _zoneTurnVelocity, _zoneRise = 1f, _zoneRiseVelocity, _zoneDistance = 1f, _zoneDistanceVelocity;
        float _zoneFree, _zoneFreeVelocity;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        void Awake()
        {
            if (follow != null) RatView.SetFrom(follow.transform);
        }

        void Start()
        {
            _distance = frontDistance;
            if (rat != null) Snap();
        }

        void LateUpdate()
        {
            if (rat == null) return;

            Vector3 p = rat.position;
            UpdateZone(p, false);
            Vector3 look = LookPoint(p);
            transform.position = look;

            if (follow == null) return;
            float t = Mathf.InverseLerp(depthNear, depthFar, RatView.Depth(p));
            float wanted = Mathf.Lerp(frontDistance, backDistance, t);
            _distance = Mathf.SmoothDamp(_distance, wanted, ref _distanceVelocity, zoomSmoothTime);

            if (avoidOcclusion && Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + checkInterval;
                PickView(look);
            }
            _turn = Mathf.SmoothDampAngle(_turn, _turnWanted, ref _turnVelocity, turnSmoothTime, maxTurnSpeed);
            _rise = Mathf.SmoothDamp(_rise, _riseWanted, ref _riseVelocity, turnSmoothTime);

            Vector3 offset = Offset(_turn, _rise, look);
            follow.FollowOffset = offset;
            // The camera always looks at the target, and the controls follow the way it looks.
            follow.transform.rotation = Quaternion.LookRotation(-offset);
            RatView.Follow(-offset);
        }

        Vector3 Offset(Vector3 look) => Offset(_turn, _rise, look);

        /// <summary>Blends toward the angle of the <see cref="CameraZone"/> the rat is in (or the normal view outside any).</summary>
        void UpdateZone(Vector3 p, bool snap)
        {
            var zone = CameraZone.At(p);
            float turn = zone != null ? zone.turn : 0f;
            float rise = zone != null ? zone.rise : 1f;
            float dist = zone != null ? zone.distance : 1f;
            float free = zone != null && zone.ignoreWallLimits ? 1f : 0f;
            if (snap)
            {
                _zoneTurn = turn; _zoneRise = rise; _zoneDistance = dist; _zoneFree = free;
                return;
            }
            _zoneTurn = Mathf.SmoothDampAngle(_zoneTurn, turn, ref _zoneTurnVelocity, zoneBlendTime, maxTurnSpeed);
            _zoneRise = Mathf.SmoothDamp(_zoneRise, rise, ref _zoneRiseVelocity, zoneBlendTime);
            _zoneDistance = Mathf.SmoothDamp(_zoneDistance, dist, ref _zoneDistanceVelocity, zoneBlendTime);
            _zoneFree = Mathf.SmoothDamp(_zoneFree, free, ref _zoneFreeVelocity, zoneBlendTime);
        }

        Vector3 Offset(float turn, float rise, Vector3 look)
        {
            Vector3 offset = Quaternion.Euler(0f, turn + _zoneTurn, 0f)
                             * (Vector3.up * (cameraRise * rise * _zoneRise) - RatView.BaseForward * (_distance * _zoneDistance));
            offset.y = Mathf.Min(offset.y, maxCameraY - look.y);
            return offset;
        }

        /// <summary>
        /// Keeps the chosen view while it sees the rat. Once it has been blocked for <see cref="blockedDelay"/>, moves to the
        /// clear view that needs the least swing from where the camera is now (preferring small turns and the normal
        /// height). Goes back to the plain view once that has been clear for <see cref="returnDelay"/>. With no clear view
        /// it goes back to normal and <see cref="RatReveal"/> shows the rat through.
        /// </summary>
        void PickView(Vector3 look)
        {
            bool plainClear = Sees(look + Offset(0f, 1f, look));
            _plainClearFor = plainClear ? _plainClearFor + checkInterval : 0f;
            bool atPlain = _turnWanted == 0f && _riseWanted == 1f;
            if (!atPlain && _plainClearFor >= returnDelay) { _turnWanted = 0f; _riseWanted = 1f; atPlain = true; }

            if (atPlain ? plainClear : Sees(look + Offset(_turnWanted, _riseWanted, look)))
            {
                _blockedFor = 0f;
                RatVisible = true;
                return;
            }

            _blockedFor += checkInterval;
            RatVisible = false;
            if (_blockedFor < blockedDelay) return;

            float bestCost = float.MaxValue, bestTurn = 0f, bestRise = 1f;
            foreach (float rise in riseFactors)
                foreach (float turn in turnAngles)
                {
                    float cost = Mathf.Abs(Mathf.DeltaAngle(_turn, turn)) + Mathf.Abs(turn) * 0.5f + Mathf.Abs(rise - 1f) * 25f;
                    if (cost >= bestCost || !Sees(look + Offset(turn, rise, look))) continue;
                    bestCost = cost; bestTurn = turn; bestRise = rise;
                }
            if (bestCost < float.MaxValue)
            {
                _turnWanted = bestTurn;
                _riseWanted = bestRise;
                RatVisible = true;
                _blockedFor = 0f;
            }
            else
            {
                _turnWanted = 0f;
                _riseWanted = 1f;
            }
        }

        /// <summary>True when nothing but the rat (and what it carries) is between this camera position and the rat's body.</summary>
        public bool Sees(Vector3 from)
        {
            float size = RatSize.Of(rat);
            // A camera inside furniture sees nothing (rays starting inside a collider would miss it).
            if (Physics.CheckSphere(from, 0.25f * size, occluders, QueryTriggerInteraction.Ignore)) return false;
            return Clear(from, rat.position + Vector3.up * (0.5f * size)) || Clear(from, rat.position + Vector3.up * (0.9f * size));
        }

        bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 1e-4f) return true;
            int count = Physics.RaycastNonAlloc(from, d / length, _hits, length, occluders, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = _hits[i].collider;
                if (c.transform.IsChildOf(rat)) continue;
                var carried = c.GetComponentInParent<Carryable>();
                if (carried != null && carried.IsHeld) continue;
                return false;
            }
            return true;
        }

        void Snap()
        {
            UpdateZone(rat.position, true);
            Vector3 look = LookPoint(rat.position);
            transform.position = look;
            if (follow == null) return;
            follow.FollowOffset = Offset(look);
            follow.transform.rotation = Quaternion.LookRotation(-Offset(look));
            // Start at the close distance instead of gliding in from wherever the camera was placed in the scene.
            var cam = follow.GetComponent<CinemachineCamera>();
            if (cam != null) cam.PreviousStateIsValid = false;
        }

        Vector3 LookPoint(Vector3 p)
        {
            float lateral = RatView.Lateral(p);
            float clamped = Mathf.Lerp(Mathf.Clamp(lateral, lookMinX, lookMaxX), lateral, _zoneFree);
            Vector3 look = p + RatView.BaseRight * (clamped - lateral);
            look.y = Mathf.Max(lookMinY, p.y + lookHeight);
            return look;
        }
    }
}
