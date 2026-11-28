using System;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// 2.5D movement for the rat, built on the Third Person Starter Assets rig
    /// (CharacterController + Starter Assets animator). One speed, four directions
    /// (A/D = left/right, W = away from camera, S = toward camera), jump, always-safe falls.
    /// Distances and speeds are in rat heights (1 unit in the greybox) and are scaled by <see cref="RatSize"/>, so a rat
    /// scaled down for the real-size kitchen moves the same relative to its body. A/D and W/S follow <see cref="RatView"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(RatInput))]
    public class RatController : MonoBehaviour
    {
        [Header("Movement (world units)")]
        public float moveSpeed = 3f;
        [Tooltip("Ground acceleration, units/s^2")]
        public float groundAcceleration = 33.75f;
        [Tooltip("Air control acceleration, units/s^2")]
        public float airAcceleration = 13.5f;
        [Range(0f, 0.3f)] public float rotationSmoothTime = 0.107f;

        [Header("Jump")]
        public float jumpHeight = 1.5f;
        public float gravity = -30f;
        public float fallTimeout = 0.12f;
        public float terminalVelocity = -45f;

        [Header("Ground check")]
        public float groundedOffset = 0.15f;
        public float groundedRadius = 0.2f;

        [Header("Gripping a heavy object [A-5]")]
        [Tooltip("Push speed. Slower than walking; no jumping while gripping")]
        public float heavyMoveSpeed = 1.35f;
        [Tooltip("Pull speed, steady while pulling. Slower than pushing: pulling something heavy backwards is hard")]
        public float heavyPullSpeed = 0.45f;

        [Header("Walk animation")]
        [Tooltip("How far the walk clip travels per second at full size (Starter Assets: 2, its Speed value for walking). " +
                 "The walk plays at moveSpeed / (this x rat scale), so the feet stay planted")]
        public float walkClipSpeed = 2f;

        [Header("Bumping loose props")]
        [Tooltip("Speed a bumped prop is given at least, in rat heights/s. Walking into it pushes it at the rat's own speed")]
        public float pushPower = 2.5f;
        [Tooltip("Bumped props get a little more than the rat's speed, so they move ahead of it instead of being walked into")]
        public float pushSpeedShare = 1.15f;
        [Tooltip("How much a bump tips a prop over (0 slides it, 1 pushes it where it was touched, toppling tall cups)")]
        [Range(0f, 1f)] public float tipping = 0.6f;
        [Tooltip("Rigidbodies heavier than this are never moved by bumping (heavy objects need a grip)")]
        public float pushMaxMass = 5f;

        /// <summary>A foot touched the ground (walk clip animation event). RatAudio plays the step; never noise (A-7).</summary>
        public event Action Footstep;

        public bool Grounded { get; private set; } = true;
        public bool ExternalControl { get; private set; }
        public float JumpVelocity => Mathf.Sqrt(jumpHeight * -2f * gravity) * Size;

        /// <summary>Rat height in world units (see <see cref="RatSize"/>). Every distance and speed setting is multiplied by it.</summary>
        public float Size => RatSize.Of(transform);
        /// <summary>Walking speed in world units/s.</summary>
        public float MoveSpeed => moveSpeed * Size;
        /// <summary>Push speed of a gripped heavy object in world units/s.</summary>
        public float HeavyMoveSpeed => heavyMoveSpeed * Size;
        public Vector3 HorizontalVelocity => _horizontalVelocity;

        /// <summary>Non-zero while gripping a heavy object: the only axis the rat may move along (toward = push, away = pull).</summary>
        public Vector3 GripAxis { get; set; }
        public bool GrippingHeavy => GripAxis != Vector3.zero;

        /// <summary>While gripping a heavy object: 1 when pushing, -1 when pulling, 0 when not moving it (no input or no room).</summary>
        public float HeavyIntent { get; private set; }

        CharacterController _cc;
        RatInput _input;
        RatGrip _grip;
        Animator _animator;
        Vector3 _horizontalVelocity;
        float _verticalVelocity;
        float _rotationVelocity;
        float _fallTimer;
        float _animBlend;
        bool _externalGroundedAnim = true;
        readonly Collider[] _groundHits = new Collider[8];

        static readonly int AnimSpeed = Animator.StringToHash("Speed");
        static readonly int AnimGrounded = Animator.StringToHash("Grounded");
        static readonly int AnimJump = Animator.StringToHash("Jump");
        static readonly int AnimFreeFall = Animator.StringToHash("FreeFall");
        static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _input = GetComponent<RatInput>();
            _grip = GetComponent<RatGrip>();
            _animator = GetComponent<Animator>();
        }

        void Update()
        {
            if (ExternalControl)
            {
                UpdateAnimatorExternal();
                return;
            }

            GroundedCheck();
            JumpAndGravity();
            Move();
        }

        // ---- external control (climbing, hanging) -------------------------------------------------

        /// <summary>Hand the rat over to another system (climbing). The CharacterController is switched off.</summary>
        public void BeginExternalControl(bool groundedAnim = true)
        {
            ExternalControl = true;
            HeavyIntent = 0f;
            _externalGroundedAnim = groundedAnim;
            _cc.enabled = false;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        /// <summary>Take the rat back, optionally launching it (jump-off) or just dropping it (release).</summary>
        public void EndExternalControl(Vector3 horizontalVelocity, float verticalVelocity)
        {
            ExternalControl = false;
            _cc.enabled = true;
            _horizontalVelocity = horizontalVelocity;
            _verticalVelocity = verticalVelocity;
            _fallTimer = fallTimeout;
            Grounded = false;
        }

        public void SetPosition(Vector3 position) => transform.position = position;

        public void FaceDirection(Vector3 direction, float turnSpeed = 14f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        // ---- locomotion -------------------------------------------------------------------------------

        void GroundedCheck()
        {
            float size = Size;
            Vector3 center = transform.position + Vector3.up * ((groundedRadius - groundedOffset) * size);
            int count = Physics.OverlapSphereNonAlloc(center, groundedRadius * size, _groundHits, ~0, QueryTriggerInteraction.Ignore);
            bool grounded = false;
            for (int i = 0; i < count; i++)
            {
                if (_groundHits[i].transform.root == transform.root) continue;
                grounded = true;
                break;
            }
            Grounded = grounded;
        }

        void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimer = fallTimeout;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f * Size;

                if (_input.ConsumeJump() && !GrippingHeavy)
                {
                    _verticalVelocity = JumpVelocity;
                    if (_animator) _animator.SetBool(AnimJump, true);
                }
            }
            else if (_fallTimer >= 0f)
            {
                _fallTimer -= Time.deltaTime;
            }

            float size = Size;
            if (_verticalVelocity > terminalVelocity * size) _verticalVelocity += gravity * size * Time.deltaTime;
        }

        void Move()
        {
            Vector2 move = _input.Move;
            Vector3 wish = RatView.ToWorld(move);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            float size = Size;
            float speed = moveSpeed * size;
            HeavyIntent = 0f;
            if (GrippingHeavy)
            {
                // Only the facing axis counts: toward the object pushes, away pulls.
                wish = GripAxis * Mathf.Clamp(Vector3.Dot(wish, GripAxis), -1f, 1f);
                bool pulling = Vector3.Dot(wish, GripAxis) < 0f;
                speed = (pulling ? heavyPullSpeed : heavyMoveSpeed) * size;
                // Push or pull only as far as the space around the object allows.
                if (_grip != null && wish.sqrMagnitude > 0.01f && !_grip.HeavyCanMove(wish * speed * Time.deltaTime))
                    wish = Vector3.zero;
                if (wish.sqrMagnitude > 0.01f) HeavyIntent = pulling ? -1f : 1f;
            }
            bool hasInput = wish.sqrMagnitude > 0.01f;

            Vector3 target = hasInput ? wish.normalized * speed : Vector3.zero;
            float accel = (Grounded ? groundAcceleration : airAcceleration) * size;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, target, accel * Time.deltaTime);

            if (hasInput && !GrippingHeavy)
            {
                float targetYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref _rotationVelocity, rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            Vector3 motion = (_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
            _cc.Move(motion);

            // Walls and props stop us: keep the real velocity so we never build up hidden speed.
            Vector3 actual = _cc.velocity;
            _horizontalVelocity = new Vector3(actual.x, 0f, actual.z);

            UpdateAnimator(hasInput);
        }

        void UpdateAnimator(bool hasInput)
        {
            if (!_animator) return;

            // Starter Assets blend tree: 0 = idle, 2 = walk, 6 = run. We only walk, so scale to the walk value.
            float speedFraction = moveSpeed > 0f ? _horizontalVelocity.magnitude / MoveSpeed : 0f;
            _animBlend = Mathf.Lerp(_animBlend, speedFraction * 2f, Time.deltaTime * 12f);
            if (_animBlend < 0.01f) _animBlend = 0f;

            // The blend travels (blend x rat scale) units/s at MotionSpeed 1, so this one rate keeps the feet planted at
            // any speed up to moveSpeed (about 3.6x for the rat). Standing still, the idle breathes at its own pace.
            float walkRate = MoveSpeed / Mathf.Max(0.0001f, walkClipSpeed * transform.lossyScale.y);
            _animator.SetFloat(AnimSpeed, _animBlend);
            _animator.SetFloat(AnimMotionSpeed, Mathf.Lerp(1f, walkRate, Mathf.Clamp01(_animBlend * 2f)));
            _animator.SetBool(AnimGrounded, Grounded);

            if (Grounded)
            {
                _animator.SetBool(AnimJump, false);
                _animator.SetBool(AnimFreeFall, false);
            }
            else if (_fallTimer < 0f)
            {
                _animator.SetBool(AnimFreeFall, true);
            }
        }

        void UpdateAnimatorExternal()
        {
            if (!_animator) return;
            _animator.SetFloat(AnimSpeed, 0f);
            _animator.SetFloat(AnimMotionSpeed, 1f);
            _animator.SetBool(AnimGrounded, _externalGroundedAnim);
            _animator.SetBool(AnimJump, false);
            _animator.SetBool(AnimFreeFall, false);
        }

        // ---- physics bumping --------------------------------------------------------------------------

        /// <summary>
        /// Walking into a loose prop (a cup, a small plate, a towel roll) pushes it ahead of the rat, no grip needed, and
        /// tips it when touched high up. A carryable waiting where the art placed it (held still) comes loose when bumped.
        /// Pushed props fall off edges and make noise like any other: they are the clutter that makes the kitchen hard.
        /// </summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody body = hit.collider.attachedRigidbody;
            if (body == null || body.mass > pushMaxMass) return;
            if (hit.moveDirection.y < -0.3f) return; // standing on it, not bumping it

            if (body.isKinematic)
            {
                var item = body.GetComponent<Carryable>();
                if (item == null || item.IsHeld) return;
                item.MakeLoose(); // knocked loose
            }

            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            if (push.sqrMagnitude < 1e-6f) return;
            push.Normalize();
            float speed = Mathf.Max(pushPower * Size, _horizontalVelocity.magnitude * pushSpeedShare);
            float along = Vector3.Dot(body.linearVelocity, push);
            if (along >= speed) return; // already moving away faster than the rat
            Vector3 change = push * (speed - along);

            // Pushed partly at the touch point (tips tall things over), partly at the middle (slides them).
            body.AddForceAtPosition(change * tipping, hit.point, ForceMode.VelocityChange);
            body.AddForce(change * (1f - tipping), ForceMode.VelocityChange);
        }

        // ---- animation events from the Starter Assets clips (feel only, A-7) ---------------------------

        void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight >= 0.5f) Footstep?.Invoke();
        }

        /// <summary>Receiver for the land clips' event. Landing sounds come from RatAudio's grounded check instead,
        /// which also covers falls that skip the land clip.</summary>
        void OnLand(AnimationEvent animationEvent) { }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Grounded ? new Color(0f, 1f, 0f, 0.35f) : new Color(1f, 0f, 0f, 0.35f);
            float size = Size;
            Gizmos.DrawSphere(transform.position + Vector3.up * ((groundedRadius - groundedOffset) * size), groundedRadius * size);
        }
    }
}
