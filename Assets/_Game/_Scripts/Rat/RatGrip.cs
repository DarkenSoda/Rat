using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Hold left mouse to grip, release to let go (no toggle).
    /// Priority when several things are in reach: light objects first, then marked edges and surfaces (empty hands only).
    /// Heavy objects: grab any side from the ground, then push (toward) or pull (away) along that side's line, slower,
    /// no jump. The object keeps its distance to the rat and both stop when the object would hit something.
    /// </summary>
    [RequireComponent(typeof(RatController), typeof(RatInput), typeof(RatClimb))]
    public class RatGrip : MonoBehaviour
    {
        [Tooltip("Where a carried object floats, in front of the rat's chest. Created automatically when missing.")]
        public Transform holdAnchor;

        [Header("Reach (world units)")]
        public float reachDistance = 0.7f;
        public float reachRadius = 0.7f;
        public float reachHeight = 0.5f;
        [Range(-1f, 1f)] public float minFacingDot = 0.2f;

        [Header("Hold anchor, used when it has to be created")]
        public Vector3 anchorOffset = new Vector3(0f, 0.5f, 0.75f);

        [Header("Carrying between the hands")]
        [Tooltip("Height of the carried object's centre above the feet")]
        public float carryHeight = 0.5f;
        [Tooltip("Gap between the rat's chest and the near side of the carried object")]
        public float carryReach = 0.14f;

        public Carryable Held { get; private set; }
        public HeavyObject HeavyGripped { get; private set; }

        [Tooltip("The heavy object lets go if the gap to the rat grows past this")]
        public float heavyMaxGap = 2.6f;
        [Tooltip("Space kept free in front of a moving heavy object")]
        public float heavySkin = 0.03f;
        [Tooltip("Falling faster than this lets go: the object was pushed off an edge")]
        public float heavyFallSpeed = 1.5f;
        [Tooltip("Gap between the rat's body and a gripped heavy object; the rat steps in to it after grabbing")]
        public float heavyContactGap = 0.04f;
        [Tooltip("Speed of that step in (units/s)")]
        public float heavyStepInSpeed = 3f;

        RatController _rat;
        RatInput _input;
        RatClimb _climb;
        CharacterController _cc;
        Collider[] _heavyColliders;
        Vector3 _heavyOffset;
        float _stepIn;
        readonly Collider[] _hits = new Collider[16];

        void Awake()
        {
            _rat = GetComponent<RatController>();
            _input = GetComponent<RatInput>();
            _climb = GetComponent<RatClimb>();
            _cc = GetComponent<CharacterController>();

            if (holdAnchor == null)
            {
                var go = new GameObject("HoldAnchor");
                holdAnchor = go.transform;
                holdAnchor.SetParent(transform, false);
                // Offsets are in world units; undo the rat's scale so they stay the same size.
                Vector3 s = transform.lossyScale;
                holdAnchor.localPosition = new Vector3(anchorOffset.x / s.x, anchorOffset.y / s.y, anchorOffset.z / s.z);
            }
        }

        void Update()
        {
            if (!_input.GripHeld)
            {
                _climb.NeedsRelease = false;
                if (Held != null) PutDown();
                if (HeavyGripped != null) ReleaseHeavy();
                return;
            }

            if (HeavyGripped != null)
            {
                Vector3 gap = HeavyGripped.transform.position - transform.position;
                gap.y = 0f;
                bool falling = HeavyGripped.Body.linearVelocity.y < -heavyFallSpeed;
                if (!_rat.Grounded || falling || gap.magnitude > heavyMaxGap) { ReleaseHeavy(); return; }
                StepInToHeavy();
                return;
            }

            if (_rat.ExternalControl || _climb.NeedsRelease || Held != null) return;

            if (!TryPickUp() && !TryGrabHeavy()) _climb.TryStart();
        }

        void FixedUpdate()
        {
            if (HeavyGripped == null) return;

            // The object keeps the gap it had when grabbed, so it moves exactly as far as the rat does. The rat walks
            // freely (it ignores the object it holds); HeavyCanMove stops it before the object would hit something.
            var body = HeavyGripped.Body;
            Vector3 target = transform.position + _rat.GripAxis * _stepIn + _heavyOffset;
            Vector3 step = Vector3.Project(target - body.position, _rat.GripAxis);
            Vector3 v = step / Time.fixedDeltaTime;
            v = Vector3.ClampMagnitude(v, _rat.heavyMoveSpeed * 2f);
            body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);
        }

        /// <summary>True when the gripped object has room to move by this step (world units, horizontal).</summary>
        public bool HeavyCanMove(Vector3 step)
        {
            if (HeavyGripped == null || step.sqrMagnitude < 1e-8f) return true;
            float distance = step.magnitude + heavySkin;
            foreach (var hit in HeavyGripped.Body.SweepTestAll(step.normalized, distance, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue; // the rat itself
                if (hit.normal.y > 0.7f) continue;                          // the floor it slides on
                return false;
            }
            return true;
        }

        void LateUpdate()
        {
            if (Held == null) return;
            GetCarryPose(Held, out Vector3 position, out Quaternion rotation);
            Held.transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// Where a carried object sits for the rat's current position: centred between the hands, its near side just
        /// in front of the chest, whatever its size. Hand IK uses the same pose, so hands and object never lag apart.
        /// </summary>
        public void GetCarryPose(Carryable item, out Vector3 position, out Quaternion rotation)
        {
            rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 centre = transform.position + Vector3.up * carryHeight + transform.forward * (carryReach + item.HalfSize.z);
            position = centre - rotation * item.LocalCenter;
        }

        bool TryPickUp()
        {
            if (!_rat.Grounded) return false; // in the air grip only catches edges and surfaces

            Vector3 center = transform.position + transform.forward * reachDistance + Vector3.up * reachHeight;
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius, _hits, ~0, QueryTriggerInteraction.Ignore);

            Carryable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var item = _hits[i].GetComponentInParent<Carryable>();
                if (item == null || item.IsHeld) continue;

                Vector3 to = item.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.05f && Vector3.Dot(to.normalized, transform.forward) < minFacingDot) continue;

                float d = to.sqrMagnitude;
                if (d < bestDist) { best = item; bestDist = d; }
            }

            if (best == null) return false;

            best.BeginCarry(transform.eulerAngles.y);
            Held = best;
            return true;
        }

        bool TryGrabHeavy()
        {
            if (!_rat.Grounded) return false;

            Vector3 center = transform.position + transform.forward * reachDistance + Vector3.up * reachHeight;
            int count = Physics.OverlapSphereNonAlloc(center, reachRadius, _hits, ~0, QueryTriggerInteraction.Ignore);

            HeavyObject best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var heavy = _hits[i].GetComponentInParent<HeavyObject>();
                if (heavy == null) continue;

                Vector3 to = heavy.transform.position - transform.position;
                to.y = 0f;
                if (Vector3.Dot(to.normalized, transform.forward) < minFacingDot) continue;
                if (to.sqrMagnitude < bestDist) { best = heavy; bestDist = to.sqrMagnitude; }
            }
            if (best == null) return false;

            // The side the rat stands on decides the line: toward the object pushes, away pulls.
            Vector3 fromObject = transform.position - best.transform.position;
            Vector3 side = Mathf.Abs(fromObject.x) > Mathf.Abs(fromObject.z)
                ? new Vector3(Mathf.Sign(fromObject.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(fromObject.z));
            Vector3 axis = -side;
            transform.rotation = Quaternion.LookRotation(axis);

            HeavyGripped = best;
            best.IsGripped = true;
            _rat.GripAxis = axis;
            _heavyColliders = best.GetComponentsInChildren<Collider>();
            SetIgnoreHeavy(true);

            // The rat may grab from arm's length: it steps in until its body is against the object, hands on the face.
            Vector3 face = best.GetComponent<Collider>() is Collider box ? box.ClosestPoint(transform.position + Vector3.up * 0.5f) : best.Body.position;
            float toFace = Vector3.Dot(face - transform.position, axis);
            _stepIn = Mathf.Max(0f, toFace - (_cc != null ? _cc.radius * transform.lossyScale.x : 0.22f) - heavyContactGap);
            _heavyOffset = best.Body.position - (transform.position + axis * _stepIn);
            _heavyOffset.y = 0f;
            return true;
        }

        void ReleaseHeavy()
        {
            var body = HeavyGripped.Body;
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
            HeavyGripped.IsGripped = false;
            SetIgnoreHeavy(false);
            HeavyGripped = null;
            _rat.GripAxis = Vector3.zero;
        }

        void StepInToHeavy()
        {
            if (_stepIn <= 0f || _cc == null || !_cc.enabled) return;
            float step = Mathf.Min(_stepIn, heavyStepInSpeed * Time.deltaTime);
            _cc.Move(_rat.GripAxis * step);
            _stepIn -= step;
        }

        /// <summary>The rat walks through the object it holds; the object's own movement keeps them apart.</summary>
        void SetIgnoreHeavy(bool ignore)
        {
            if (_cc == null || _heavyColliders == null) return;
            foreach (var c in _heavyColliders)
                if (c != null && !c.isTrigger) Physics.IgnoreCollision(_cc, c, ignore);
        }

        /// <summary>Let go of the carried object in front of the rat. Silent: it is set down on the surface below.</summary>
        void PutDown()
        {
            var item = Held;
            Held = null;

            Vector3 p = item.transform.position;
            if (_rat.Grounded && Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.root != transform.root)
            {
                p.y = hit.point.y + item.BottomOffset + 0.02f;
            }

            item.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            item.EndCarry();
        }

        /// <summary>Hand the carried object over without setting it down (used by the terrier).</summary>
        public Carryable TakeHeld()
        {
            var item = Held;
            Held = null;
            return item;
        }
    }
}
