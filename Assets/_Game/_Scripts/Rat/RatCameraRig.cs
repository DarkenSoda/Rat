using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RatGame
{
    /// <summary>
    /// Sits on the camera follow target. Cinemachine does the damped following; this script
    ///  - places the target at the rat (clamped so the kitchen edges stay in frame),
    ///  - eases the camera in when the rat goes deeper (W) and out when it comes closer (S),
    ///  - shifts the view a little while an arrow key is held (Up/Left/Right when nothing blocks the camera, Down only
    ///    when the rat is above the kitchen floor), and glides back to the rat on release,
    ///  - jolts the view briefly when the rat lands from a high drop (feel only).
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

        /// <summary>This frame's landing jolt, added to the camera after Cinemachine's damping (see <see cref="CameraShake"/>).</summary>
        public Vector3 Shake { get; private set; }

        /// <summary>True while the camera has a clear line to the rat (see <see cref="RatReveal"/>).</summary>
        public bool RatVisible { get; private set; } = true;

        [Header("Arrow-key look (hold to shift, release to glide back)")]
        [Tooltip("Furthest the arrows shift the view, in rat heights")]
        public float lookShift = 2f;
        public float lookShiftSmoothTime = 0.35f;
        [Tooltip("The camera keeps this far from anything that blocks the shift, in rat heights")]
        public float lookShiftClearance = 0.3f;
        [Tooltip("Down works only while the rat's feet are this far above the floor it started on, in rat heights")]
        public float aboveFloorHeight = 0.5f;

        [Header("Landing shake (feel only: falls stay safe and silent)")]
        [Tooltip("A drop shorter than this lands without a shake, in rat heights (jumping off things the rat jumps onto)")]
        public float shakeMinDrop = 3f;
        [Tooltip("A drop this long or longer gives the full shake, in rat heights")]
        public float shakeFullDrop = 8f;
        [Tooltip("How far the view jolts on the strongest landing, in rat heights")]
        public float shakeAmplitude = 0.4f;
        [Tooltip("Seconds the shake takes to die away")]
        public float shakeDuration = 0.45f;
        [Tooltip("Jolts per second")]
        public float shakeFrequency = 22f;

        float _distance;
        float _distanceVelocity;
        RatInput _input;
        RatController _controller;
        bool _wasOnGround = true;
        float _fallTopY;
        float _shakeStrength, _shakeTime = float.MaxValue, _shakeSeed;
        float _floorY;
        float _shiftX, _shiftY, _shiftXVelocity, _shiftYVelocity;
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
            if (follow != null)
            {
                RatView.SetFrom(follow.transform);
                // The follow damping would smooth a jolt away: the shake goes on after it.
                var shake = follow.GetComponent<CameraShake>();
                if (shake == null) shake = follow.gameObject.AddComponent<CameraShake>();
                shake.rig = this;
            }
        }

        void Start()
        {
            _distance = frontDistance;
            if (rat == null) return;
            _input = rat.GetComponent<RatInput>();
            _controller = rat.GetComponent<RatController>();
            _fallTopY = rat.position.y;
            _floorY = rat.position.y;
            Snap();
        }

        void LateUpdate()
        {
            if (rat == null) return;

            Vector3 p = rat.position;
            UpdateZone(p, false);
            Vector3 look = LookPoint(p);

            if (follow == null) { transform.position = look; return; }
            float t = Mathf.InverseLerp(depthNear, depthFar, RatView.Depth(p));
            float wanted = Mathf.Lerp(frontDistance, backDistance, t);
            _distance = Mathf.SmoothDamp(_distance, wanted, ref _distanceVelocity, zoomSmoothTime);

            look = ShiftLook(look, p);
            transform.position = look;
            Shake = LandingShake(p);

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

        /// <summary>
        /// Keeps the highest point since the rat left the ground (or let go of a climb). Landing after a drop of at least
        /// <see cref="shakeMinDrop"/> jolts the view, harder for longer drops, dying away over <see cref="shakeDuration"/>.
        /// The jolt moves the camera without turning it; <see cref="CameraShake"/> applies it.
        /// </summary>
        Vector3 LandingShake(Vector3 ratPosition)
        {
            float size = RatSize.Of(rat);
            // Climbing is not falling: a fall starts where the rat lets go.
            bool climbing = _controller != null && _controller.ExternalControl;
            bool onGround = climbing || _controller == null || _controller.Grounded;
            if (onGround)
            {
                if (!_wasOnGround && !climbing)
                {
                    float drop = (_fallTopY - ratPosition.y) / size;
                    if (drop >= shakeMinDrop)
                    {
                        _shakeStrength = Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(shakeMinDrop, shakeFullDrop, drop));
                        _shakeTime = 0f;
                        _shakeSeed = Random.value * 100f;
                    }
                }
                _fallTopY = ratPosition.y;
            }
            else _fallTopY = Mathf.Max(_fallTopY, ratPosition.y);
            _wasOnGround = onGround;

            if (_shakeTime >= shakeDuration) return Vector3.zero;
            _shakeTime += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01(_shakeTime / shakeDuration);
            float amount = shakeAmplitude * size * _shakeStrength * fade * fade;
            float t = _shakeTime * shakeFrequency;
            // Mostly up and down, like a thud; a little sideways.
            float y = (Mathf.PerlinNoise(_shakeSeed, t) * 2f - 1f) * amount;
            float x = (Mathf.PerlinNoise(_shakeSeed + 17f, t) * 2f - 1f) * amount * 0.5f;
            return Vector3.up * y + RatView.Right * x;
        }

        /// <summary>
        /// Arrow keys: while held, the view slides up to <see cref="lookShift"/> rat heights that way; released, it glides
        /// back. Each direction stops short of anything in the camera's way (furniture above, walls at the sides) and of
        /// the kitchen ends and ceiling. Down works only when the rat is up off the floor.
        /// </summary>
        Vector3 ShiftLook(Vector3 look, Vector3 ratPosition)
        {
            float size = RatSize.Of(rat);
            float max = lookShift * size;
            var keyboard = Keyboard.current;
            bool canLook = keyboard != null && (_input == null || !_input.Locked);
            float x = 0f, y = 0f;
            if (canLook)
            {
                if (keyboard.rightArrowKey.isPressed) x += max;
                if (keyboard.leftArrowKey.isPressed) x -= max;
                if (keyboard.upArrowKey.isPressed) y += max;
                if (keyboard.downArrowKey.isPressed && ratPosition.y > _floorY + aboveFloorHeight * size) y -= max;
            }

            Vector3 right = RatView.Right;
            Vector3 camera = look + Offset(look);

            // Sideways: no further than a wall or object beside the camera, or the kitchen ends.
            // Checked on the side being looked toward, or (while gliding back) the side the view is still shifted to.
            float sign = x != 0f ? Mathf.Sign(x) : _shiftX >= 0f ? 1f : -1f;
            float limitX = Room(camera, right * sign, max, size);
            float along = Vector3.Dot(right, RatView.BaseRight) * sign;
            if (Mathf.Abs(along) > 0.1f)
            {
                float lateral = Vector3.Dot(look, RatView.BaseRight);
                float endRoom = Mathf.Max(0f, along > 0f ? lookMaxX - lateral : lateral - lookMinX) / Mathf.Abs(along);
                limitX = Mathf.Min(limitX, Mathf.Lerp(endRoom, max, _zoneFree));
            }
            x = Mathf.Clamp(x, -limitX, limitX);
            _shiftX = Mathf.SmoothDamp(_shiftX, x, ref _shiftXVelocity, lookShiftSmoothTime);
            _shiftX = sign > 0f ? Mathf.Min(_shiftX, limitX) : Mathf.Max(_shiftX, -limitX);

            // Up / down: no further than whatever is above or below the (sideways-shifted) camera, the ceiling or the floor limit.
            Vector3 shifted = camera + right * _shiftX;
            float up = Mathf.Min(Room(shifted, Vector3.up, max, size), Mathf.Max(0f, maxCameraY - camera.y));
            float down = Mathf.Min(Room(shifted, Vector3.down, max, size), Mathf.Max(0f, look.y - lookMinY));
            y = Mathf.Clamp(y, -down, up);
            _shiftY = Mathf.SmoothDamp(_shiftY, y, ref _shiftYVelocity, lookShiftSmoothTime);
            _shiftY = Mathf.Clamp(_shiftY, -down, up);

            return look + right * _shiftX + Vector3.up * _shiftY;
        }

        /// <summary>How far the camera can move from <paramref name="from"/> along <paramref name="direction"/> (up to max) before it would touch something.</summary>
        float Room(Vector3 from, Vector3 direction, float max, float size)
        {
            float radius = lookShiftClearance * size;
            int count = Physics.SphereCastNonAlloc(from, radius, direction, _hits, max, occluders, QueryTriggerInteraction.Ignore);
            float room = max;
            for (int i = 0; i < count; i++)
            {
                var c = _hits[i].collider;
                if (c.transform.IsChildOf(rat)) continue;
                var carried = c.GetComponentInParent<Carryable>();
                if (carried != null && carried.IsHeld) continue;
                // A hit at distance 0 means the sphere already overlaps it at the start: then the camera does not shift that way.
                room = Mathf.Min(room, _hits[i].distance);
            }
            return room;
        }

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
